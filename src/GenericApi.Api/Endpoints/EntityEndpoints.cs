using System.Reflection;
using System.Text.Json;
using GenericApi.Application.Abstractions;
using GenericApi.Application.Mapping;
using GenericApi.Application.Metadata;
using GenericApi.Application.Querying;
using GenericApi.Domain.Common;

namespace GenericApi.Api.Endpoints;

/// <summary>Maps list / get / create / replace / patch / delete for every entity in the registry.</summary>
public static class EntityEndpoints
{
    public static IEndpointRouteBuilder MapEntityEndpoints(this IEndpointRouteBuilder app)
    {
        var registry = app.ServiceProvider.GetRequiredService<EntityRegistry>();
        var api = app.MapGroup("/api");
        var mapEntity = typeof(EntityEndpoints).GetMethod(nameof(MapEntity), BindingFlags.NonPublic | BindingFlags.Static)!;

        // Children are reached through their parent only.
        foreach (var meta in registry.Entities.Where(e => !e.IsChild))
            mapEntity.MakeGenericMethod(meta.Type).Invoke(null, [api, meta]);

        return app;
    }

    private static void MapEntity<T>(RouteGroupBuilder api, EntityMetadata meta) where T : BaseEntity, new()
    {
        var group = api.MapGroup("/" + meta.Route).WithTags(meta.Name);
        var ops = meta.Operations; // [ApiEntity(Operations = ...)]; an endpoint left out is simply not mapped

        if (ops.HasFlag(ApiOps.List)) group.MapGet("/", async (HttpRequest request, IService<T> service, EntityMapper mapper, CancellationToken ct) =>
        {
            var query = request.Query.Select(q => KeyValuePair.Create(q.Key, (string?)q.Value.ToString()));
            var page = await service.ListAsync(QueryOptionsParser.Parse(meta, query), ct);

            return Results.Ok(new PagedResult<Dictionary<string, object?>>(
                page.Items.Select(mapper.ToResponse).ToList(), page.Page, page.PageSize, page.TotalCount));
        });

        if (ops.HasFlag(ApiOps.Get)) group.MapGet("/{id:int}", async (int id, IService<T> service, EntityMapper mapper, CancellationToken ct) =>
            Results.Ok(mapper.ToResponse(await service.GetAsync(id, ct))));

        if (ops.HasFlag(ApiOps.Create)) group.MapPost("/", async (JsonElement body, IService<T> service, EntityMapper mapper, CancellationToken ct) =>
        {
            var created = await service.CreateAsync(mapper.Create<T>(body), ct);
            return Results.Created($"/api/{meta.Route}/{created.Id}", mapper.ToResponse(created));
        });

        // PUT replaces every updatable field; PATCH changes only the fields that are sent.
        if (ops.HasFlag(ApiOps.Update)) group.MapPut("/{id:int}", async (int id, JsonElement body, IService<T> service, EntityMapper mapper, CancellationToken ct) =>
            Results.Ok(mapper.ToResponse(await service.UpdateAsync(id, e => mapper.Update(e, body, partial: false), ct))));

        if (ops.HasFlag(ApiOps.Update)) group.MapPatch("/{id:int}", async (int id, JsonElement body, IService<T> service, EntityMapper mapper, CancellationToken ct) =>
            Results.Ok(mapper.ToResponse(await service.UpdateAsync(id, e => mapper.Update(e, body, partial: true), ct))));

        if (ops.HasFlag(ApiOps.Delete)) group.MapDelete("/{id:int}", async (int id, IService<T> service, CancellationToken ct) =>
        {
            await service.DeleteAsync(id, ct);
            return Results.NoContent();
        });

        // Business operations: every [Action] method of the entity's business service.
        foreach (var action in EntityAction.Find<T>())
        {
            group.MapPost($"/{{id:int}}/{action.Name}", async (int id, HttpContext context, EntityMapper mapper, CancellationToken ct) =>
            {
                var service = context.RequestServices.GetRequiredService(action.ServiceType);
                var run = action.Method.CreateDelegate<Func<int, CancellationToken, Task<T>>>(service);
                return Results.Ok(mapper.ToResponse(await run(id, ct)));
            });
        }
    }
}
