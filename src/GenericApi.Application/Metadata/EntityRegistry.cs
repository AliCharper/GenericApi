using System.Reflection;
using GenericApi.Domain.Common;

namespace GenericApi.Application.Metadata;

/// <summary>
/// Scans assemblies for <see cref="BaseEntity"/> subclasses. This list drives everything:
/// the EF model, the generic repositories/services and the CRUD endpoints.
/// </summary>
public sealed class EntityRegistry
{
    private readonly Dictionary<Type, EntityMetadata> _byType;

    public EntityRegistry(params Assembly[] assemblies)
    {
        Entities = assemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.IsSubclassOf(typeof(BaseEntity)))
            .OrderBy(t => t.Name, StringComparer.Ordinal)
            .Select(t => new EntityMetadata(t))
            .ToArray();

        _byType = Entities.ToDictionary(e => e.Type);

        // Second pass: relations can only be resolved once every entity is known.
        foreach (var entity in Entities)
        {
            foreach (var relation in entity.Includes.Concat(entity.Children))
            {
                relation.Target = Get(relation.TargetType);
                if (relation.IsCollection) relation.Target.IsChild = true;
            }
        }

        var duplicate = Entities.Where(e => !e.IsChild).GroupBy(e => e.Route).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new InvalidOperationException(
                $"Entities {string.Join(", ", duplicate.Select(e => e.Name))} share the route '{duplicate.Key}'. Set [ApiEntity(\"...\")] on one of them.");
    }

    public IReadOnlyList<EntityMetadata> Entities { get; }

    public EntityMetadata Get(Type type) => _byType.TryGetValue(type, out var meta)
        ? meta
        : throw new InvalidOperationException($"{type.Name} is not a registered entity.");

    public EntityMetadata Get<T>() where T : BaseEntity => Get(typeof(T));
}
