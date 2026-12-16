using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;
using GenericApi.Application.Abstractions;
using GenericApi.Application.Metadata;
using GenericApi.Domain.Common;

namespace GenericApi.Api.Tools;

/// <summary>
/// <c>dotnet run --project src/GenericApi.Api -- export-entities out.json</c>
/// Reads every entity by reflection and writes it in the document shape of the Entity designer
/// artifact, so the designer shows exactly what the code says. Needs no database and starts no server.
/// </summary>
public static class DesignerExport
{
    public static void Write(string path)
    {
        var registry = new EntityRegistry(typeof(BaseEntity).Assembly);
        var index = 0;

        var documents = registry.Entities.Select(meta =>
        {
            // The designer keeps this picture of the code in its "code" collection and
            // compares the user's edits (collection "entities") against it.
            var data = Describe(meta, registry);
            data["order"] = ++index;
            return new { op = "merge", path = "code/e_" + meta.Name.ToLowerInvariant(), data };
        });

        File.WriteAllText(path, JsonSerializer.Serialize(new { documents }));
        Console.WriteLine($"Exported {registry.Entities.Count} entities to {Path.GetFullPath(path)}");
    }

    private static Dictionary<string, object?> Describe(EntityMetadata meta, EntityRegistry registry)
    {
        var attribute = meta.Type.GetCustomAttribute<ApiEntityAttribute>();
        var sort = meta.DefaultSort?.Split(',')[0].Trim();
        var actions = EntityAction.Find(meta.Type);
        var hasBusiness = typeof(IService<>).Assembly.GetTypes().Any(t =>
            t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
            && t.IsAssignableTo(typeof(IService<>).MakeGenericType(meta.Type)));

        return new Dictionary<string, object?>
        {
            ["name"] = meta.Name,
            ["route"] = attribute?.Route ?? string.Empty,
            ["fields"] = Fields(meta, registry).ToList(),
            ["ops"] = new Dictionary<string, bool>
            {
                ["list"] = meta.Operations.HasFlag(ApiOps.List),
                ["get"] = meta.Operations.HasFlag(ApiOps.Get),
                ["create"] = meta.Operations.HasFlag(ApiOps.Create),
                ["update"] = meta.Operations.HasFlag(ApiOps.Update),
                ["delete"] = meta.Operations.HasFlag(ApiOps.Delete),
            },
            ["pageSize"] = meta.DefaultPageSize,
            ["sortField"] = sort is null ? string.Empty : meta.Find(sort.TrimStart('-', '+'))!.Name,
            ["sortDesc"] = sort?.StartsWith('-') ?? false,
            ["actions"] = actions.Select(a => a.Name).ToList(),
            ["hasBusiness"] = hasBusiness,
        };
    }

    private static IEnumerable<Dictionary<string, object?>> Fields(EntityMetadata meta, EntityRegistry registry)
    {
        // The key that ties a child to its parent is plumbing, not a field of the design.
        var parentKeys = registry.Entities.SelectMany(e => e.Children)
            .Where(c => c.TargetType == meta.Type).Select(c => c.ForeignKey).ToHashSet();

        var properties = meta.Type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .OrderBy(p => p.MetadataToken);

        foreach (var property in properties)
        {
            if (parentKeys.Contains(property)) continue;

            if (meta.Children.FirstOrDefault(c => c.Property == property) is { } children)
            {
                yield return Compact(Field(property.Name, "children", children.In, reference: children.TargetType.Name));
                continue;
            }

            if (meta.Find(property.Name) is not { } field || field.Property != property) continue; // navigations

            // "CategoryId" next to a "Category" navigation is a reference.
            var navigation = property.Name.EndsWith("Id", StringComparison.Ordinal) && field.UnderlyingType == typeof(int)
                ? meta.Type.GetProperty(property.Name[..^2])
                : null;
            if (navigation is not null && !navigation.PropertyType.IsSubclassOf(typeof(BaseEntity))) navigation = null;

            var type = navigation is not null ? "reference" : TypeName(field.UnderlyingType);
            if (type is null) continue; // a type the designer has no choice for

            var result = Field(property.Name, type, field.In,
                reference: navigation?.PropertyType.Name ?? string.Empty,
                include: navigation?.IsDefined(typeof(IncludeAttribute)) ?? false);

            var range = property.GetCustomAttribute<RangeAttribute>();
            result["required"] = field.IsRequired;
            result["nullable"] = field.Type.IsValueType && field.AllowsNull;
            result["maxLength"] = property.GetCustomAttribute<MaxLengthAttribute>()?.Length;
            result["min"] = Bound(range?.Minimum);
            result["max"] = Bound(range?.Maximum);
            result["enumValues"] = field.UnderlyingType.IsEnum ? string.Join(", ", Enum.GetNames(field.UnderlyingType)) : string.Empty;
            result["filterable"] = field.IsFilterable;
            result["sortable"] = field.IsSortable;
            result["searchable"] = field.IsSearchable;
            result["unique"] = field.IsUnique;
            yield return Compact(result);
        }
    }

    private static Dictionary<string, object?> Field(string name, string type, ApiIn @in, string reference = "", bool include = false) => new()
    {
        ["id"] = "f_" + name,
        ["name"] = name,
        ["type"] = type,
        ["nullable"] = false,
        ["required"] = false,
        ["maxLength"] = null,
        ["min"] = null,
        ["max"] = null,
        ["enumValues"] = string.Empty,
        ["ref"] = reference,
        ["create"] = @in.HasFlag(ApiIn.Create),
        ["update"] = @in.HasFlag(ApiIn.Update),
        ["response"] = @in.HasFlag(ApiIn.Response),
        ["filterable"] = false,
        ["sortable"] = false,
        ["searchable"] = false,
        ["unique"] = false,
        ["include"] = include,
    };

    // The designer fills in defaults itself, so only what differs from them is written:
    // in/out flags default to true, everything else to false/empty.
    private static Dictionary<string, object?> Compact(Dictionary<string, object?> field)
    {
        field.Remove("id");
        foreach (var (key, value) in field.ToList())
        {
            var isDefault = key is "create" or "update" or "response"
                ? value is true
                : value is null or false or "";
            if (isDefault) field.Remove(key);
        }

        return field;
    }

    private static string? TypeName(Type type) => type.IsEnum ? "enum" : type.Name switch
    {
        nameof(String) => "string",
        nameof(Int32) => "int",
        nameof(Int64) => "long",
        nameof(Decimal) => "decimal",
        nameof(Double) => "double",
        nameof(Boolean) => "bool",
        nameof(DateTime) => "DateTime",
        nameof(DateOnly) => "DateOnly",
        nameof(Guid) => "Guid",
        _ => null,
    };

    // [Range(0, int.MaxValue)] means "no upper limit": show it as empty.
    private static double? Bound(object? value)
    {
        if (value is null) return null;
        var number = Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture);
        return number is >= int.MaxValue or <= int.MinValue ? null : number;
    }
}
