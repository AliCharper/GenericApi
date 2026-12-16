using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text;
using System.Text.Json;
using GenericApi.Domain.Common;

namespace GenericApi.Application.Metadata;

/// <summary>One scalar property of an entity and its role in the API.</summary>
public sealed class FieldMetadata
{
    internal FieldMetadata(PropertyInfo property)
    {
        Property = property;
        Name = property.Name;
        JsonName = JsonNamingPolicy.CamelCase.ConvertName(property.Name);
        Type = property.PropertyType;
        UnderlyingType = Nullable.GetUnderlyingType(Type) ?? Type;
        In = property.GetCustomAttribute<ApiAttribute>()?.In ?? ApiIn.All;
        IsFilterable = property.IsDefined(typeof(FilterableAttribute));
        IsSortable = property.IsDefined(typeof(SortableAttribute));
        IsSearchable = UnderlyingType == typeof(string) && property.IsDefined(typeof(SearchableAttribute));
        IsUnique = property.IsDefined(typeof(UniqueAttribute));
        IsRequired = property.IsDefined(typeof(RequiredAttribute));
    }

    public PropertyInfo Property { get; }
    public string Name { get; }
    public string JsonName { get; }
    public Type Type { get; }
    public Type UnderlyingType { get; }
    public ApiIn In { get; }
    public bool IsFilterable { get; }
    public bool IsSortable { get; }
    public bool IsSearchable { get; }
    public bool IsUnique { get; }
    public bool IsRequired { get; }

    /// <summary>True when null can be assigned (reference type or Nullable&lt;T&gt;).</summary>
    public bool AllowsNull => !Type.IsValueType || Nullable.GetUnderlyingType(Type) is not null;

    /// <summary>Human-readable type for error messages and the metadata endpoint.</summary>
    public string TypeName => UnderlyingType.IsEnum
        ? $"one of {string.Join(", ", Enum.GetNames(UnderlyingType))}"
        : UnderlyingType.Name switch
        {
            nameof(String) => "string",
            nameof(Int32) => "int",
            nameof(Int64) => "long",
            nameof(Boolean) => "bool",
            nameof(Decimal) => "decimal",
            nameof(Double) => "double",
            nameof(DateTime) => "datetime",
            nameof(Guid) => "guid",
            var other => other.ToLowerInvariant(),
        };

    public object? GetValue(object entity) => Property.GetValue(entity);
    public void SetValue(object entity, object? value) => Property.SetValue(entity, value);

    internal static bool IsScalar(Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        return t.IsPrimitive || t.IsEnum
            || t == typeof(string) || t == typeof(decimal) || t == typeof(Guid)
            || t == typeof(DateTime) || t == typeof(DateTimeOffset)
            || t == typeof(DateOnly) || t == typeof(TimeOnly) || t == typeof(TimeSpan);
    }
}

/// <summary>Everything the generic pipeline needs to know about one entity, read once by reflection.</summary>
public sealed class EntityMetadata
{
    private readonly Dictionary<string, FieldMetadata> _byName;

    internal EntityMetadata(Type type)
    {
        Type = type;
        Name = type.Name;
        var api = type.GetCustomAttribute<ApiEntityAttribute>();
        Route = api?.Route ?? ToRoute(type.Name);
        Operations = api?.Operations ?? ApiOps.All;
        DefaultPageSize = api is { PageSize: > 0 } ? Math.Min(api.PageSize, MaxPageSize) : 20;
        DefaultSort = string.IsNullOrWhiteSpace(api?.DefaultSort) ? null : api.DefaultSort;

        // Id first, then the entity's own properties, then the audit fields.
        Fields = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p is { CanRead: true, CanWrite: true } && FieldMetadata.IsScalar(p.PropertyType))
            .OrderBy(p => p.Name == nameof(BaseEntity.Id) ? 0 : p.DeclaringType == typeof(BaseEntity) ? 2 : 1)
            .ThenBy(p => p.MetadataToken)
            .Select(p => new FieldMetadata(p))
            .ToArray();

        _byName = Fields.ToDictionary(f => f.Name, StringComparer.OrdinalIgnoreCase);

        // A wrong default sort would break every list request, so fail at startup instead.
        foreach (var part in (DefaultSort ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            if (Find(part.TrimStart('-', '+')) is not { IsSortable: true })
                throw new InvalidOperationException($"[ApiEntity(DefaultSort = \"{DefaultSort}\")] on {Name}: '{part}' is not a [Sortable] field.");

        var relations = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => RelationMetadata.TryCreate(type, p))
            .OfType<RelationMetadata>()
            .ToArray();
        Includes = relations.Where(r => !r.IsCollection).ToArray();
        Children = relations.Where(r => r.IsCollection).ToArray();
    }

    public Type Type { get; }
    public string Name { get; }
    public const int MaxPageSize = 200;

    public string Route { get; }

    /// <summary>The CRUD endpoints this entity exposes.</summary>
    public ApiOps Operations { get; }

    /// <summary>Page size when the client sends none.</summary>
    public int DefaultPageSize { get; }

    /// <summary>Sort when the client sends none (query syntax), or null for "by Id".</summary>
    public string? DefaultSort { get; }

    public IReadOnlyList<FieldMetadata> Fields { get; }

    /// <summary><c>[Include]</c> references: related records returned inside the response.</summary>
    public IReadOnlyList<RelationMetadata> Includes { get; }

    /// <summary><c>[Children]</c> lists: owned records nested in requests and responses.</summary>
    public IReadOnlyList<RelationMetadata> Children { get; }

    /// <summary>True when another entity owns this one through <c>[Children]</c>; it then has no endpoints of its own.</summary>
    public bool IsChild { get; internal set; }

    /// <summary>Navigation paths to load with this entity, e.g. <c>Items</c>, <c>Items.Product</c>.</summary>
    public IReadOnlyList<string> IncludePaths => _includePaths ??= BuildPaths([]).ToArray();
    private string[]? _includePaths;

    private IEnumerable<string> BuildPaths(HashSet<Type> visiting)
    {
        foreach (var include in Includes)
            yield return include.Name;

        if (!visiting.Add(Type)) yield break; // self-owning chain: stop
        foreach (var children in Children)
        {
            yield return children.Name;
            foreach (var path in children.Target.BuildPaths(visiting))
                yield return $"{children.Name}.{path}";
        }

        visiting.Remove(Type);
    }

    /// <summary>Finds a field by its C# or JSON name (case-insensitive).</summary>
    public FieldMetadata? Find(string name) => _byName.GetValueOrDefault(name);

    public IEnumerable<FieldMetadata> FieldsIn(ApiIn where) => Fields.Where(f => f.In.HasFlag(where));

    // OrderItem -> order-items, Category -> categories
    private static string ToRoute(string name)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            if (char.IsUpper(name[i]) && i > 0) sb.Append('-');
            sb.Append(char.ToLowerInvariant(name[i]));
        }

        var s = sb.ToString();
        if (s.Length > 1 && s[^1] == 'y' && !"aeiou".Contains(s[^2])) return s[..^1] + "ies";
        if (s.EndsWith('s') || s.EndsWith('x') || s.EndsWith('z') || s.EndsWith("ch") || s.EndsWith("sh")) return s + "es";
        return s + "s";
    }
}
