using System.ComponentModel.DataAnnotations;

namespace GenericApi.Domain.Common;

/// <summary>
/// Every class that derives from this is discovered by reflection and gets
/// a table, a repository, a service and CRUD endpoints automatically.
/// </summary>
public abstract class BaseEntity
{
    [Api(ApiIn.Response), Filterable, Sortable]
    public int Id { get; set; }

    [Api(ApiIn.Response), Sortable]
    public DateTime CreatedAt { get; set; }

    [Api(ApiIn.Response)]
    public DateTime? UpdatedAt { get; set; }

    /// <summary>Optimistic concurrency token; never exposed.</summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = [];
}
