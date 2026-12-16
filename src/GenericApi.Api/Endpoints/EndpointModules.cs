using GenericApi.Application.Abstractions;
using GenericApi.Application.Metadata;
using GenericApi.Domain.Common;

namespace GenericApi.Api.Endpoints;

/// <summary>
/// For the rare endpoint that is neither CRUD nor an <c>[Action]</c> on a business service
/// (a report, a file download, ...). Implement this anywhere in the Api project; every
/// implementation is found by reflection and mapped under <c>/api</c>.
/// </summary>
public interface IEndpointModule
{
    void Map(IEndpointRouteBuilder api);
}

public static class EndpointModules
{
    public static IEndpointRouteBuilder MapEndpointModules(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        var modules = typeof(EndpointModules).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.IsAssignableTo(typeof(IEndpointModule)));

        foreach (var module in modules)
            ((IEndpointModule)Activator.CreateInstance(module)!).Map(api);

        return app;
    }
}

/// <summary><c>GET /api/_meta</c> — the contract of every entity, as derived from its attributes.</summary>
public sealed class MetaEndpoints : IEndpointModule
{
    public void Map(IEndpointRouteBuilder api)
    {
        api.MapGet("/_meta", (EntityRegistry registry) => registry.Entities.Where(e => !e.IsChild).Select(e => new
        {
            entity = e.Name,
            route = $"/api/{e.Route}",
            operations = e.Operations.ToString(),
            pageSize = e.DefaultPageSize,
            defaultSort = e.DefaultSort,
            create = Describe(e, ApiIn.Create),
            update = Describe(e, ApiIn.Update),
            response = Describe(e, ApiIn.Response),
            filterable = Names(e, f => f.IsFilterable),
            sortable = Names(e, f => f.IsSortable),
            searchable = Names(e, f => f.IsSearchable),
            actions = EntityAction.Find(e.Type).Select(a => $"POST /api/{e.Route}/{{id}}/{a.Name}"),
        })).WithTags("Meta");
    }

    private static Dictionary<string, object> Describe(EntityMetadata entity, ApiIn where, System.Reflection.PropertyInfo? skip = null, bool deep = true)
    {
        var shape = new Dictionary<string, object>();
        foreach (var f in entity.FieldsIn(where).Where(f => f.Property != skip))
            shape[f.JsonName] = f.TypeName + (f.IsRequired ? ", required" : f.AllowsNull ? ", nullable" : string.Empty);

        if (!deep) return shape;

        if (where == ApiIn.Response)
            foreach (var include in entity.Includes)
                shape[include.JsonName] = Describe(include.Target, where, deep: false);

        foreach (var children in entity.Children.Where(c => c.In.HasFlag(where)))
        {
            // In an update, an element with an id changes that child; without one it is added.
            var item = Describe(children.Target, where, children.ForeignKey);
            if (where == ApiIn.Update)
                item = new Dictionary<string, object>(item.Prepend(KeyValuePair.Create("id", (object)"int, omit to add a new one")));
            shape[children.JsonName] = new[] { item };
        }

        return shape;
    }

    private static IEnumerable<string> Names(EntityMetadata entity, Func<FieldMetadata, bool> predicate)
        => entity.FieldsIn(ApiIn.Response).Where(predicate).Select(f => f.JsonName);
}
