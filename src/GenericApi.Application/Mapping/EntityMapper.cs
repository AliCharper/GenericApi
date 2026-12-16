using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using GenericApi.Application.Exceptions;
using GenericApi.Application.Metadata;
using GenericApi.Domain.Common;

namespace GenericApi.Application.Mapping;

/// <summary>
/// The only mapper in the solution. There are no DTO classes: the request and response
/// shapes of an entity are derived from its properties and their attributes.
/// </summary>
public sealed class EntityMapper(EntityRegistry registry)
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
    };

    /// <summary>Builds a new entity (with its children) from a create request. Only <see cref="ApiIn.Create"/> members are read.</summary>
    public T Create<T>(JsonElement body) where T : BaseEntity, new()
    {
        var entity = new T();
        var errors = new ValidationErrors();
        Bind(entity, registry.Get<T>(), body, ApiIn.Create, partial: true, path: string.Empty, skip: null, errors);
        errors.ThrowIfAny();
        return entity;
    }

    /// <summary>
    /// Applies an update request onto an existing entity. Only <see cref="ApiIn.Update"/> members are touched.
    /// With <paramref name="partial"/> false (PUT) a scalar field missing from the body is reset to its default;
    /// with true (PATCH) it is left alone.
    /// A children list is only changed when it is present in the body, and then it is the new full list:
    /// an element with an <c>id</c> updates that child, one without is added, children left out are deleted.
    /// </summary>
    public void Update<T>(T entity, JsonElement body, bool partial) where T : BaseEntity
    {
        var errors = new ValidationErrors();
        Bind(entity, registry.Get<T>(), body, ApiIn.Update, partial, path: string.Empty, skip: null, errors);
        errors.ThrowIfAny();
    }

    /// <summary>Projects an entity to its response shape: scalar fields, included references and children.</summary>
    public Dictionary<string, object?> ToResponse(BaseEntity entity)
        => ToResponse(entity, registry.Get(entity.GetType()), skip: null, deep: true);

    /// <summary>
    /// A detached copy of the entity's values and of its children (a "before" picture for business rules).
    /// Included references point to the same objects as the original.
    /// </summary>
    public T Snapshot<T>(T entity) where T : BaseEntity, new()
        => (T)Snapshot(entity, registry.Get<T>());

    private static Dictionary<string, object?> ToResponse(BaseEntity entity, EntityMetadata meta, PropertyInfo? skip, bool deep)
    {
        var response = new Dictionary<string, object?>();
        foreach (var field in meta.FieldsIn(ApiIn.Response))
            if (field.Property != skip)
                response[field.JsonName] = field.GetValue(entity);

        // An included record is rendered flat (its own fields only), which also rules out cycles.
        if (!deep) return response;

        foreach (var include in meta.Includes)
        {
            var related = include.GetReference(entity);
            response[include.JsonName] = related is null ? null : ToResponse(related, include.Target, skip: null, deep: false);
        }

        foreach (var children in meta.Children.Where(c => c.In.HasFlag(ApiIn.Response)))
        {
            response[children.JsonName] = children.GetList(entity).Cast<BaseEntity>()
                .OrderBy(child => child.Id == 0 ? int.MaxValue : child.Id)
                .Select(child => ToResponse(child, children.Target, children.ForeignKey, deep: true))
                .ToList();
        }

        return response;
    }

    private static BaseEntity Snapshot(BaseEntity entity, EntityMetadata meta)
    {
        var copy = (BaseEntity)Activator.CreateInstance(meta.Type)!;
        foreach (var field in meta.Fields)
            field.SetValue(copy, field.GetValue(entity));

        foreach (var include in meta.Includes)
            include.Property.SetValue(copy, include.GetReference(entity));

        foreach (var children in meta.Children)
        {
            var list = children.GetList(copy);
            foreach (BaseEntity child in children.GetList(entity))
                list.Add(Snapshot(child, children.Target));
        }

        return copy;
    }

    private static void Bind(BaseEntity entity, EntityMetadata meta, JsonElement body, ApiIn mode, bool partial, string path, PropertyInfo? skip, ValidationErrors errors)
    {
        if (body.ValueKind != JsonValueKind.Object)
        {
            errors.Add(path.Length == 0 ? "body" : path.TrimEnd('.'), "Must be a JSON object.");
            return;
        }

        var values = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in body.EnumerateObject())
            values[property.Name] = property.Value;

        object? defaults = null;

        // Anything in the body that is not writable in this mode is ignored,
        // so a client can never set Id, audit fields or response-only values.
        foreach (var field in meta.FieldsIn(mode))
        {
            if (field.Property == skip) continue;

            if (!values.TryGetValue(field.JsonName, out var json))
            {
                if (!partial)
                    field.SetValue(entity, field.GetValue(defaults ??= Activator.CreateInstance(meta.Type)!));
                continue;
            }

            if (json.ValueKind == JsonValueKind.Null)
            {
                if (field.AllowsNull) field.SetValue(entity, null);
                else errors.Add(path + field.JsonName, "Must not be null.");
                continue;
            }

            try
            {
                field.SetValue(entity, json.Deserialize(field.Type, JsonOptions));
            }
            catch (JsonException)
            {
                errors.Add(path + field.JsonName, $"Invalid value. Expected {field.TypeName}.");
            }
        }

        foreach (var children in meta.Children.Where(c => c.In.HasFlag(mode)))
            if (values.TryGetValue(children.JsonName, out var json))
                BindChildren(entity, children, json, mode, partial, path + children.JsonName, errors);
    }

    private static void BindChildren(BaseEntity parent, RelationMetadata relation, JsonElement json, ApiIn mode, bool partial, string path, ValidationErrors errors)
    {
        if (json.ValueKind != JsonValueKind.Array)
        {
            errors.Add(path, "Must be an array.");
            return;
        }

        var list = relation.GetList(parent);
        var existing = list.Cast<BaseEntity>().Where(c => c.Id != 0).ToDictionary(c => c.Id);
        var result = new List<BaseEntity>();
        var index = 0;

        foreach (var element in json.EnumerateArray())
        {
            var itemPath = $"{path}[{index++}].";
            var id = mode == ApiIn.Update ? ReadId(element) : 0;

            if (id == 0)
            {
                var child = (BaseEntity)Activator.CreateInstance(relation.TargetType)!;
                Bind(child, relation.Target, element, ApiIn.Create, partial: true, itemPath, relation.ForeignKey, errors);
                result.Add(child);
            }
            else if (!existing.Remove(id, out var child))
            {
                errors.Add(itemPath + "id", $"No item with id {id} belongs to this {parent.GetType().Name} (or it is listed twice).");
            }
            else
            {
                Bind(child, relation.Target, element, ApiIn.Update, partial, itemPath, relation.ForeignKey, errors);
                result.Add(child);
            }
        }

        // The body is the new full list: whatever was not sent back is removed (and deleted on save).
        list.Clear();
        foreach (var child in result)
            list.Add(child);
    }

    private static int ReadId(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object) return 0;
        foreach (var property in element.EnumerateObject())
            if (property.Name.Equals("id", StringComparison.OrdinalIgnoreCase)
                && property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetInt32(out var id))
                return id;
        return 0;
    }
}
