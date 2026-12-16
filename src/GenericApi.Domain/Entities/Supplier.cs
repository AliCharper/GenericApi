using System.ComponentModel.DataAnnotations;
using GenericApi.Domain.Common;

namespace GenericApi.Domain.Entities;

public class Supplier : BaseEntity
{
    [Required, MaxLength(200), Unique, Filterable, Sortable, Searchable]
    public string CompanyName { get; set; } = string.Empty;

    [MaxLength(200), Searchable]
    public string? ContactName { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }

    [Range(0, 5), Filterable, Sortable]
    public int Rating { get; set; }
}
