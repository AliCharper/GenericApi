using GenericApi.Application.Querying;
using GenericApi.Domain.Common;

namespace GenericApi.Application.Abstractions;

/// <summary>
/// The use cases of one entity type. Resolved as <c>GenericService&lt;T&gt;</c> unless
/// a business class for <typeparamref name="T"/> exists in Application/Business.
/// </summary>
public interface IService<T> where T : BaseEntity
{
    Task<PagedResult<T>> ListAsync(QueryOptions options, CancellationToken ct = default);

    /// <exception cref="Exceptions.NotFoundException">No row has this id.</exception>
    Task<T> GetAsync(int id, CancellationToken ct = default);

    Task<T> CreateAsync(T entity, CancellationToken ct = default);

    /// <param name="applyChanges">Mutates the loaded entity (the API passes the request mapper here).</param>
    Task<T> UpdateAsync(int id, Action<T> applyChanges, CancellationToken ct = default);

    Task DeleteAsync(int id, CancellationToken ct = default);
}
