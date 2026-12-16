namespace GenericApi.Domain.Common;

/// <summary>Where a property takes part in the HTTP contract.</summary>
[Flags]
public enum ApiIn
{
    None = 0,
    Create = 1,
    Update = 2,
    Response = 4,
    Request = Create | Update,
    All = Create | Update | Response,
}

/// <summary>
/// Controls in which request/response shapes a property appears.
/// A property without this attribute is in all of them (<see cref="ApiIn.All"/>).
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ApiAttribute(ApiIn @in) : Attribute
{
    public ApiIn In { get; } = @in;
}

/// <summary>The CRUD endpoints an entity can have.</summary>
[Flags]
public enum ApiOps
{
    None = 0,
    List = 1,
    Get = 2,
    Create = 4,
    /// <summary>PUT and PATCH.</summary>
    Update = 8,
    Delete = 16,
    All = List | Get | Create | Update | Delete,
}

/// <summary>
/// Optional entity-level settings. Without it an entity gets every endpoint,
/// the route "kebab-case plural of the class name", page size 20 and sort by Id.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class ApiEntityAttribute : Attribute
{
    public ApiEntityAttribute()
    {
    }

    public ApiEntityAttribute(string route) => Route = route;

    /// <summary>Route segment, e.g. "people".</summary>
    public string? Route { get; set; }

    /// <summary>Which CRUD endpoints exist. Leaving one out removes that endpoint.</summary>
    public ApiOps Operations { get; set; } = ApiOps.All;

    /// <summary>Page size when the client sends none (0 = the global default).</summary>
    public int PageSize { get; set; }

    /// <summary>Sort when the client sends none, in query syntax: "-createdAt" or "name,-price". Fields must be [Sortable].</summary>
    public string? DefaultSort { get; set; }
}

/// <summary>
/// On a reference to another entity (<c>public Category? Category</c>): the related record
/// is returned inside the response, as <c>"category": { ... }</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class IncludeAttribute : Attribute;

/// <summary>
/// On a <c>List&lt;TChild&gt;</c>: the children belong to this entity. They are sent and returned
/// nested (<c>"items": [ ... ]</c>), saved in the same transaction and deleted with their parent.
/// The child needs an <c>int {Parent}Id</c> property, and gets no endpoints of its own.
/// Combine with <see cref="ApiAttribute"/> to limit where the list appears.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ChildrenAttribute : Attribute;

/// <summary>The property can be used as a filter in list queries (<c>?price.gte=10</c>).</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class FilterableAttribute : Attribute;

/// <summary>The property can be used in <c>?sort=</c>.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SortableAttribute : Attribute;

/// <summary>The (string) property is matched by <c>?search=</c>.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SearchableAttribute : Attribute;

/// <summary>The value must be unique across all rows (checked by the service and enforced by a unique index).</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class UniqueAttribute : Attribute;
