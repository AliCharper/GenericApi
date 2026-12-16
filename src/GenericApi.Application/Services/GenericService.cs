using GenericApi.Application.Abstractions;
using GenericApi.Application.Exceptions;
using GenericApi.Application.Mapping;
using GenericApi.Application.Metadata;
using GenericApi.Application.Querying;
using GenericApi.Application.Validation;
using GenericApi.Domain.Common;

namespace GenericApi.Application.Services;

/// <summary>
/// CRUD for any entity: validation, uniqueness, persistence. To add business rules for an entity,
/// derive from this in Application/Business and override the hooks — the derived class is picked up
/// automatically and replaces this one for that entity.
/// </summary>
public class GenericService<T>(IRepository<T> repository, IUnitOfWork unitOfWork, EntityRegistry registry, EntityMapper mapper)
    : IService<T> where T : BaseEntity, new()
{
    protected IRepository<T> Repository { get; } = repository;
    protected IUnitOfWork UnitOfWork { get; } = unitOfWork;
    protected EntityMetadata Metadata { get; } = registry.Get<T>();

    public virtual Task<PagedResult<T>> ListAsync(QueryOptions options, CancellationToken ct = default)
        => Repository.ListAsync(options, ct);

    public virtual async Task<T> GetAsync(int id, CancellationToken ct = default)
        => await Repository.GetByIdAsync(id, ct) ?? throw new NotFoundException(Metadata.Name, id);

    public virtual async Task<T> CreateAsync(T entity, CancellationToken ct = default)
    {
        EntityValidator.Validate(entity, Metadata);
        await EnsureUniqueAsync(entity, ct);
        await BeforeCreateAsync(entity, ct);

        Repository.Add(entity);
        await UnitOfWork.SaveChangesAsync(ct);
        await Repository.LoadRelationsAsync(entity, ct);
        return entity;
    }

    public virtual async Task<T> UpdateAsync(int id, Action<T> applyChanges, CancellationToken ct = default)
    {
        var entity = await GetAsync(id, ct);
        var original = mapper.Snapshot(entity);

        applyChanges(entity);

        EntityValidator.Validate(entity, Metadata);
        await EnsureUniqueAsync(entity, ct);
        await BeforeUpdateAsync(entity, original, ct);

        await UnitOfWork.SaveChangesAsync(ct);
        await Repository.LoadRelationsAsync(entity, ct);
        return entity;
    }

    public virtual async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await GetAsync(id, ct);
        await BeforeDeleteAsync(entity, ct);

        Repository.Remove(entity);
        await UnitOfWork.SaveChangesAsync(ct);
    }

    // ---- Business hooks. Throw an AppException to reject; change other entities freely:
    // ---- everything is committed together by the single SaveChanges that follows.

    /// <summary>Runs after validation, before the insert.</summary>
    protected virtual Task BeforeCreateAsync(T entity, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Runs after validation, before the update. <paramref name="original"/> holds the values before the change.</summary>
    protected virtual Task BeforeUpdateAsync(T entity, T original, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Runs before the delete.</summary>
    protected virtual Task BeforeDeleteAsync(T entity, CancellationToken ct) => Task.CompletedTask;

    private async Task EnsureUniqueAsync(T entity, CancellationToken ct)
    {
        foreach (var field in Metadata.Fields.Where(f => f.IsUnique))
        {
            var value = field.GetValue(entity);
            if (value is null) continue;

            if (await Repository.AnyAsync(QueryableExtensions.OtherWithSameValue<T>(field, value, entity.Id), ct))
                throw new ConflictException($"Another {Metadata.Name} already has {field.JsonName} '{value}'.");
        }
    }
}
