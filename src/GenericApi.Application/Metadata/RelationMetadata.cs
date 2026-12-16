using System.Collections;
using System.Reflection;
using System.Text.Json;
using GenericApi.Domain.Common;

namespace GenericApi.Application.Metadata;

/// <summary>
/// A navigation that takes part in the API: an <c>[Include]</c> reference (one related record,
/// response only) or a <c>[Children]</c> list (owned records, nested in requests and responses).
/// </summary>
public sealed class RelationMetadata
{
    private RelationMetadata(PropertyInfo property, Type targetType, bool isCollection, ApiIn @in, PropertyInfo? foreignKey, string? inverseName)
    {
        Property = property;
        Name = property.Name;
        JsonName = JsonNamingPolicy.CamelCase.ConvertName(property.Name);
        TargetType = targetType;
        IsCollection = isCollection;
        In = @in;
        ForeignKey = foreignKey;
        InverseName = inverseName;
    }

    public PropertyInfo Property { get; }
    public string Name { get; }
    public string JsonName { get; }
    public Type TargetType { get; }
    public bool IsCollection { get; }
    public ApiIn In { get; }

    /// <summary>Children only: the child's property that holds the parent's id. Never exposed or bindable.</summary>
    public PropertyInfo? ForeignKey { get; }

    /// <summary>Children only: the child's navigation back to the parent, if it has one.</summary>
    public string? InverseName { get; }

    /// <summary>Set by the registry once every entity is known.</summary>
    public EntityMetadata Target { get; internal set; } = null!;

    public BaseEntity? GetReference(object entity) => (BaseEntity?)Property.GetValue(entity);

    public IList GetList(object entity) => (IList?)Property.GetValue(entity)
        ?? throw new InvalidOperationException($"{Property.DeclaringType!.Name}.{Name} is null. Initialize it: '= [];'.");

    internal static RelationMetadata? TryCreate(Type owner, PropertyInfo property)
    {
        var type = property.PropertyType;

        if (property.IsDefined(typeof(IncludeAttribute)))
        {
            if (!type.IsSubclassOf(typeof(BaseEntity)))
                throw new InvalidOperationException($"[Include] on {owner.Name}.{property.Name}: the property must be an entity.");

            return new RelationMetadata(property, type, isCollection: false, ApiIn.Response, null, null);
        }

        if (property.IsDefined(typeof(ChildrenAttribute)))
        {
            if (!type.IsGenericType || type.GetGenericTypeDefinition() != typeof(List<>) || !type.GetGenericArguments()[0].IsSubclassOf(typeof(BaseEntity)))
                throw new InvalidOperationException($"[Children] on {owner.Name}.{property.Name}: the property must be a List<TEntity>.");

            var child = type.GetGenericArguments()[0];
            var foreignKey = child.GetProperty(owner.Name + "Id");
            if (foreignKey?.PropertyType != typeof(int))
                throw new InvalidOperationException(
                    $"[Children] on {owner.Name}.{property.Name}: {child.Name} needs 'public int {owner.Name}Id {{ get; set; }}'.");

            var inverse = child.GetProperties().FirstOrDefault(p => p.PropertyType == owner)?.Name;
            var @in = property.GetCustomAttribute<ApiAttribute>()?.In ?? ApiIn.All;
            return new RelationMetadata(property, child, isCollection: true, @in, foreignKey, inverse);
        }

        return null;
    }
}
