using System.Linq.Expressions;
using GenericApi.Application.Abstractions;
using GenericApi.Application.Metadata;
using GenericApi.Application.Querying;
using GenericApi.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace GenericApi.Infrastructure.Persistence;

public sealed class EfRepository<T>(AppDbContext db, EntityRegistry registry) : IRepository<T> where T : BaseEntity
{
    private readonly DbSet<T> _set = db.Set<T>();
    private readonly EntityMetadata _meta = registry.Get<T>();

    public Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
        => WithRelations(_set).FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<PagedResult<T>> ListAsync(QueryOptions options, CancellationToken ct = default)
    {
        var query = _set.AsNoTracking().ApplyFilters(_meta, options);

        var total = await query.CountAsync(ct);
        var items = await WithRelations(query)
            .ApplySort(options)
            .Skip((options.Page - 1) * options.PageSize)
            .Take(options.PageSize)
            .ToListAsync(ct);

        return new PagedResult<T>(items, options.Page, options.PageSize, total);
    }

    public Task LoadRelationsAsync(T entity, CancellationToken ct = default) => LoadAsync(entity, _meta, ct);

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
        => _set.Where(predicate).ToListAsync(ct);

    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
        => _set.AnyAsync(predicate, ct);

    public void Add(T entity) => _set.Add(entity);

    public void Remove(T entity) => _set.Remove(entity);

    private IQueryable<T> WithRelations(IQueryable<T> query)
    {
        foreach (var path in _meta.IncludePaths)
            query = query.Include(path);

        // One query per children list instead of one huge join.
        return _meta.Children.Count > 0 ? query.AsSplitQuery() : query;
    }

    private async Task LoadAsync(BaseEntity entity, EntityMetadata meta, CancellationToken ct)
    {
        foreach (var include in meta.Includes)
        {
            var reference = db.Entry(entity).Reference(include.Name);
            if (reference.CurrentValue is null)
                await reference.LoadAsync(ct);
        }

        foreach (var children in meta.Children)
            foreach (BaseEntity child in children.GetList(entity))
                await LoadAsync(child, children.Target, ct);
    }
}
