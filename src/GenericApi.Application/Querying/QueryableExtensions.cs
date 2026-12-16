using System.Linq.Expressions;
using GenericApi.Application.Metadata;
using GenericApi.Domain.Common;

namespace GenericApi.Application.Querying;

/// <summary>Translates <see cref="QueryOptions"/> into LINQ expressions. Provider-agnostic: no EF types here.</summary>
public static class QueryableExtensions
{
    public static IQueryable<T> ApplyFilters<T>(this IQueryable<T> query, EntityMetadata meta, QueryOptions options)
        where T : BaseEntity
    {
        var entity = Expression.Parameter(typeof(T), "e");
        Expression? predicate = null;

        foreach (var filter in options.Filters)
        {
            var condition = Build(entity, filter);
            predicate = predicate is null ? condition : Expression.AndAlso(predicate, condition);
        }

        if (options.Search is { Length: > 0 } term)
        {
            Expression? search = null;
            foreach (var field in meta.Fields.Where(f => f.IsSearchable))
            {
                var match = Expression.Call(Expression.Property(entity, field.Property), nameof(string.Contains), null, Value(term, typeof(string)));
                search = search is null ? match : Expression.OrElse(search, match);
            }

            if (search is not null)
                predicate = predicate is null ? search : Expression.AndAlso(predicate, search);
        }

        return predicate is null ? query : query.Where(Expression.Lambda<Func<T, bool>>(predicate, entity));
    }

    /// <summary>Applies the requested sort, always ending on Id so paging is stable.</summary>
    public static IQueryable<T> ApplySort<T>(this IQueryable<T> query, QueryOptions options)
        where T : BaseEntity
    {
        IOrderedQueryable<T>? ordered = null;

        foreach (var sort in options.Sorts)
        {
            var entity = Expression.Parameter(typeof(T), "e");
            var key = Expression.Lambda(Expression.Property(entity, sort.Field.Property), entity);
            var method = (ordered is null ? "OrderBy" : "ThenBy") + (sort.Descending ? "Descending" : string.Empty);
            var source = ordered ?? query;

            ordered = (IOrderedQueryable<T>)source.Provider.CreateQuery<T>(Expression.Call(
                typeof(Queryable), method, [typeof(T), sort.Field.Type], source.Expression, Expression.Quote(key)));
        }

        return ordered is null ? query.OrderBy(e => e.Id) : ordered.ThenBy(e => e.Id);
    }

    /// <summary><c>e => e.Field == value &amp;&amp; e.Id != exceptId</c> — used for uniqueness checks.</summary>
    public static Expression<Func<T, bool>> OtherWithSameValue<T>(FieldMetadata field, object value, int exceptId)
        where T : BaseEntity
    {
        var entity = Expression.Parameter(typeof(T), "e");
        var body = Expression.AndAlso(
            Expression.Equal(Expression.Property(entity, field.Property), Value(value, field.Type)),
            Expression.NotEqual(Expression.Property(entity, nameof(BaseEntity.Id)), Value(exceptId, typeof(int))));
        return Expression.Lambda<Func<T, bool>>(body, entity);
    }

    private static Expression Build(ParameterExpression entity, FilterClause filter)
    {
        var member = Expression.Property(entity, filter.Field.Property);

        if (filter.Operator == FilterOperator.In)
            return Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), [filter.Field.Type], Expression.Constant(filter.Value), member);

        var value = Value(filter.Value, filter.Field.Type);
        return filter.Operator switch
        {
            FilterOperator.Eq => Expression.Equal(member, value),
            FilterOperator.Ne => Expression.NotEqual(member, value),
            FilterOperator.Gt => Expression.GreaterThan(member, value),
            FilterOperator.Gte => Expression.GreaterThanOrEqual(member, value),
            FilterOperator.Lt => Expression.LessThan(member, value),
            FilterOperator.Lte => Expression.LessThanOrEqual(member, value),
            FilterOperator.Contains => Expression.Call(member, nameof(string.Contains), null, value),
            FilterOperator.StartsWith => Expression.Call(member, nameof(string.StartsWith), null, value),
            FilterOperator.EndsWith => Expression.Call(member, nameof(string.EndsWith), null, value),
            _ => throw new NotSupportedException(filter.Operator.ToString()),
        };
    }

    // A member access on a holder object (rather than a bare constant) is what a C# closure
    // compiles to, so query providers send the value as a SQL parameter instead of a literal.
    private static Expression Value(object value, Type type)
    {
        var holder = Activator.CreateInstance(typeof(Holder<>).MakeGenericType(type), value)!;
        return Expression.Property(Expression.Constant(holder), nameof(Holder<int>.Value));
    }

    private sealed class Holder<TValue>(TValue value)
    {
        public TValue Value { get; } = value;
    }
}
