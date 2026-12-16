using GenericApi.Application.Metadata;

namespace GenericApi.Application.Querying;

public enum FilterOperator
{
    Eq,
    Ne,
    Gt,
    Gte,
    Lt,
    Lte,
    Contains,
    StartsWith,
    EndsWith,
    In,
}

/// <param name="Value">A value of the field's type, or for <see cref="FilterOperator.In"/> an array of it.</param>
public sealed record FilterClause(FieldMetadata Field, FilterOperator Operator, object Value);

public sealed record SortClause(FieldMetadata Field, bool Descending);

/// <summary>A validated list query: paging, sorting, filtering and free-text search.</summary>
public sealed class QueryOptions
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search { get; set; }
    public List<FilterClause> Filters { get; } = [];
    public List<SortClause> Sorts { get; } = [];
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
