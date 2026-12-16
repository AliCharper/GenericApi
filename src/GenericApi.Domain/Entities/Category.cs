using System.ComponentModel.DataAnnotations;
using GenericApi.Domain.Common;

namespace GenericApi.Domain.Entities;

/// <summary>An entity with no business class: everything about it is generic.</summary>
public class Category : BaseEntity
{
    [Required, MaxLength(100), Unique, Filterable, Sortable, Searchable]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }
}
