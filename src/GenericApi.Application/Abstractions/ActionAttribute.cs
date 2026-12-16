using System.Reflection;
using System.Text;
using GenericApi.Domain.Common;

namespace GenericApi.Application.Abstractions;

/// <summary>
/// Marks a method of a business service as an operation on one record. It is exposed automatically as
/// <c>POST /api/{entities}/{id}/{name}</c> — no endpoint code needed. The method must look like
/// <c>Task&lt;TEntity&gt; NameAsync(int id, CancellationToken ct)</c>.
/// </summary>
/// <param name="name">Route segment; default is the method name in kebab-case without "Async".</param>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ActionAttribute(string? name = null) : Attribute
{
    public string? Name { get; } = name;
}

/// <summary>An <see cref="ActionAttribute"/> method found on the business service of an entity.</summary>
public sealed record EntityAction(string Name, Type ServiceType, MethodInfo Method)
{
    /// <summary>Finds the actions of <typeparamref name="T"/> by scanning the Application assembly.</summary>
    public static IReadOnlyList<EntityAction> Find<T>() where T : BaseEntity => Find(typeof(T));

    public static IReadOnlyList<EntityAction> Find(Type entityType)
    {
        var contract = typeof(IService<>).MakeGenericType(entityType);
        var returnType = typeof(Task<>).MakeGenericType(entityType);
        var actions = new List<EntityAction>();

        var services = typeof(EntityAction).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false } && t.IsAssignableTo(contract));

        foreach (var service in services)
        {
            foreach (var method in service.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                var attribute = method.GetCustomAttribute<ActionAttribute>();
                if (attribute is null) continue;

                var parameters = method.GetParameters().Select(p => p.ParameterType);
                if (method.ReturnType != returnType || !parameters.SequenceEqual([typeof(int), typeof(CancellationToken)]))
                    throw new InvalidOperationException(
                        $"[Action] {service.Name}.{method.Name} must be 'Task<{entityType.Name}> {method.Name}(int id, CancellationToken ct)'.");

                actions.Add(new EntityAction(attribute.Name ?? ToKebab(method.Name), service, method));
            }
        }

        return actions;
    }

    // ConfirmAsync -> confirm, MarkAsPaidAsync -> mark-as-paid
    private static string ToKebab(string methodName)
    {
        if (methodName.EndsWith("Async", StringComparison.Ordinal)) methodName = methodName[..^5];
        var sb = new StringBuilder();
        for (var i = 0; i < methodName.Length; i++)
        {
            if (char.IsUpper(methodName[i]) && i > 0) sb.Append('-');
            sb.Append(char.ToLowerInvariant(methodName[i]));
        }

        return sb.ToString();
    }
}
