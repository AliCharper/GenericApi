using System.ComponentModel.DataAnnotations;
using GenericApi.Domain.Common;

namespace GenericApi.Domain.Entities;

public class Product : BaseEntity
{
    [Required, MaxLength(200), Filterable, Sortable, Searchable]
    public string Name { get; set; } = string.Empty;

    /// <summary>Set once on create, immutable afterwards.</summary>
    [Api(ApiIn.Create | ApiIn.Response)]
    [Required, MaxLength(50), Unique, Filterable, Searchable]
    public string Sku { get; set; } = string.Empty;

    [Range(0, 1_000_000_000), Filterable, Sortable]
    public decimal Price { get; set; }

    /// <summary>Accepted in requests, never returned.</summary>
    [Api(ApiIn.Request)]
    [Range(0, 1_000_000_000)]
    public decimal CostPrice { get; set; }

    [Range(0, int.MaxValue), Filterable, Sortable]
    public int Stock { get; set; }

    [Filterable]
    public bool IsActive { get; set; } = true;

    [Filterable]
    public int CategoryId { get; set; }

    /// <summary>Returned inside the product as <c>"category": { ... }</c>.</summary>
    [Include]
    public Category? Category { get; set; }
}
