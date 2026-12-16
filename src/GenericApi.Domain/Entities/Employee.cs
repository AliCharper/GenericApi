using System.ComponentModel.DataAnnotations;
using GenericApi.Domain.Common;

namespace GenericApi.Domain.Entities;

public class Employee : BaseEntity
{
    [Required, MaxLength(200), Filterable, Sortable, Searchable]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(10), Unique, Filterable]
    public string NationalCode { get; set; } = string.Empty;

    [Range(0, 1_000_000_000), Filterable, Sortable]
    public decimal Salary { get; set; }

    [Filterable, Sortable]
    public DateOnly? HireDate { get; set; }

    [Filterable]
    public bool IsActive { get; set; } = true;
}