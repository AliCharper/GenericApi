using System.Linq.Expressions;
using GenericApi.Application.Querying;
using GenericApi.Domain.Common;

namespace GenericApi.Application.Abstractions;

/// <summary>Data access for one entity type. Implemented once, generically, in Infrastructure.</summary>
public interface IRepository<T> where T : BaseEntity
{
    /// <summary>
    /// Returns the tracked entity, with its children and included references loaded,
    /// so changes to it are saved by <see cref="IUnitOfWork"/>.
    /// </summary>
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Loads the included references that are not loaded yet (after an insert, or after a foreign key changed).</summary>
    Task LoadRelationsAsync(T entity, CancellationToken ct = default);

    Task<PagedResult<T>> ListAsync(QueryOptions options, CancellationToken ct = default);

    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);

    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);

    void Add(T entity);

    void Remove(T entity);
}

/// <summary>Commits everything changed through the repositories in this request as one transaction.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
