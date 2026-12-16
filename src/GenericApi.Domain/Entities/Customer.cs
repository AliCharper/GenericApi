using System.ComponentModel.DataAnnotations;
using GenericApi.Domain.Common;

namespace GenericApi.Domain.Entities;

public class Customer : BaseEntity
{
    [Required, MaxLength(200), Filterable, Sortable, Searchable]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(20), Unique, Filterable, Searchable]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(200), Filterable]
    public string? City { get; set; }

    [Filterable, Sortable]
    public DateOnly? BirthDate { get; set; }

    [Filterable]
    public bool IsVip { get; set; }
}
