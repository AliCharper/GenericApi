using System.ComponentModel.DataAnnotations;
using GenericApi.Domain.Common;

namespace GenericApi.Domain.Entities;

public enum WarehouseKind
{
    Main,
    Cold,
    Transit,
}

public class Warehouse : BaseEntity
{
    [Required, MaxLength(100), Unique, Filterable, Sortable, Searchable]
    public string Name { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Address { get; set; }

    [Filterable]
    public WarehouseKind Kind { get; set; }

    [Range(0, 1_000_000), Filterable, Sortable]
    public int Capacity { get; set; }
}
