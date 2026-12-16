using System.Reflection;
using GenericApi.Application.Abstractions;
using GenericApi.Application.Mapping;
using GenericApi.Application.Metadata;
using GenericApi.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GenericApi.Application;

public static class DependencyInjection
{
    /// <param name="entityAssemblies">Assemblies to scan for entities (normally just the Domain assembly).</param>
    public static IServiceCollection AddApplication(this IServiceCollection services, params Assembly[] entityAssemblies)
    {
        services.AddSingleton(new EntityRegistry(entityAssemblies));
        services.AddSingleton<EntityMapper>();

        // Every entity gets the generic service...
        services.AddScoped(typeof(IService<>), typeof(GenericService<>));

        // ...unless a business class implements IService<ThatEntity>. A closed registration
        // wins over the open generic one, and the class is also resolvable by its own type
        // for its extra operations (e.g. OrderService.ConfirmAsync).
        var businessServices =
            from type in typeof(DependencyInjection).Assembly.GetTypes()
            where type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
            from contract in type.GetInterfaces()
            where contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IService<>)
            select (type, contract);

        foreach (var (type, contract) in businessServices)
        {
            services.AddScoped(type);
            services.AddScoped(contract, provider => provider.GetRequiredService(type));
        }

        return services;
    }
}
