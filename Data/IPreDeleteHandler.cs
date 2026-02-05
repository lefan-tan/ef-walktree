using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Task = System.Threading.Tasks.Task;

namespace ef_walk_tree.Data;

/// <summary>
/// Interface for handlers that execute cleanup logic before entities are deleted.
/// Implement this interface to perform external resource cleanup (S3, files, APIs, etc.)
/// before the entity is removed from the database.
/// </summary>
public interface IPreDeleteHandler<TEntity>
    where TEntity : class
{
    Task HandleAsync(Guid teamId, IEnumerable<TEntity> entities, CancellationToken ct = default);
}

public static class PreDeleteHandlerExtensions
{
    /// <summary>
    /// Scans assemblies for IPreDeleteHandler implementations and registers them in DI.
    /// If no assemblies are provided, scans the calling assembly.
    /// </summary>
    public static IServiceCollection AddPreDeleteHandlers(
        this IServiceCollection services,
        params Assembly[] assemblies
    )
    {
        if (assemblies.Length == 0)
            assemblies = [Assembly.GetCallingAssembly()];

        var handlerInterfaceType = typeof(IPreDeleteHandler<>);

        foreach (var assembly in assemblies)
        {
            var handlerTypes = assembly
                .GetTypes()
                .Where(t => t is { IsClass: true, IsAbstract: false })
                .Where(t =>
                    t.GetInterfaces()
                        .Any(i =>
                            i.IsGenericType && i.GetGenericTypeDefinition() == handlerInterfaceType
                        )
                );

            foreach (var handlerType in handlerTypes)
            {
                var serviceType = handlerType
                    .GetInterfaces()
                    .First(i =>
                        i.IsGenericType && i.GetGenericTypeDefinition() == handlerInterfaceType
                    );

                services.TryAddScoped(serviceType, handlerType);
            }
        }

        return services;
    }
}
