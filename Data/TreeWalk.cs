using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace ef_walk_tree.Data;

using ef_walk_tree.Models;
using Task = System.Threading.Tasks.Task;

public class EntityDeletionService : IEntityDeletionService
{
    private readonly AppDbContext _context;
    private readonly IServiceProvider _serviceProvider;

    public EntityDeletionService(AppDbContext context, IServiceProvider serviceProvider)
    {
        _context = context;
        _serviceProvider = serviceProvider;
    }

    public void PrintDependencyGraph(Type startingEntityType)
    {
        var model = _context.Model;

        var startingEntity = model
            .GetEntityTypes()
            .FirstOrDefault(e => e.ClrType == startingEntityType);

        if (startingEntity == null)
        {
            throw new InvalidOperationException(
                $"Entity type {startingEntityType.Name} not found in model"
            );
        }

        var graph = BuildDependencyGraph(startingEntity);
        AnsiConsole.MarkupLine($"[bold green]Dependency graph for {startingEntityType.Name}[/]\n");

        foreach (var (entity, dependents) in graph)
        {
            var dependentCount = dependents.Count;
            var color = dependentCount == 0 ? "grey" : "green";
            AnsiConsole.MarkupLine(
                $"[{color}]{entity.ClrType.Name}[/] ({dependentCount} dependents)"
            );

            foreach (var dependent in dependents)
            {
                AnsiConsole.MarkupLine($"  └─ [grey]{dependent.ClrType.Name}[/]");
            }
        }
    }

    /// <summary>
    /// Builds a dependency graph starting from the root entity.
    /// The graph maps each entity to the set of entities that DEPEND ON it (have FK pointing to it).
    /// For deletion: graph[A] contains all entities that must be deleted BEFORE A can be deleted.
    /// </summary>
    /// <returns>
    ///     A dictionary where Key = entity, Value = entities that depend on Key (have FK to Key).
    ///     Ex. Team -> [TeamMember, Workspace, Project, ...] (these must be deleted before Team)
    /// </returns>
    public Dictionary<IEntityType, HashSet<IEntityType>> BuildDependencyGraph(IEntityType root)
    {
        // Graph: Key = entity, Value = entities that depend on Key (have FK pointing to Key)
        // For deletion: to delete Key, first delete everything in Value
        var graph = new Dictionary<IEntityType, HashSet<IEntityType>>();
        var visited = new HashSet<IEntityType>();
        var queue = new Queue<IEntityType>();

        queue.Enqueue(root);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!visited.Add(current))
                continue;

            // Ensure current entity is in the graph
            if (!graph.ContainsKey(current))
                graph[current] = [];

            // 1. Find entities that reference current (they have FK pointing TO current)
            //    These entities DEPEND ON current, so add them to current's dependents
            //    For deletion: these must be deleted BEFORE current
            foreach (var fk in current.GetReferencingForeignKeys())
            {
                var dependent = fk.DeclaringEntityType;
                if (dependent == current)
                    continue; // skip self-reference

                // Add dependent to current's list of dependents
                graph[current].Add(dependent);

                // Ensure dependent is in the graph
                if (!graph.ContainsKey(dependent))
                    graph[dependent] = [];

                queue.Enqueue(dependent);
            }

            // 2. Explore entities that current points TO (current has FK to them)
            //    We need to include these in the graph for completeness
            foreach (var fk in current.GetForeignKeys())
            {
                var principal = fk.PrincipalEntityType;
                if (principal == current)
                    continue; // skip self-reference

                // Ensure principal is in the graph
                if (!graph.ContainsKey(principal))
                    graph[principal] = [];

                // Add current as a dependent of principal
                graph[principal].Add(current);

                queue.Enqueue(principal);
            }
        }

        return graph;
    }

    /// <summary>
    /// Deletes a team and all entities that belong to it.
    /// Uses topological sort to determine the correct deletion order.
    /// </summary>
    public async Task DeleteTeamAsync(Guid teamId)
    {
        var teamEntityType =
            _context.Model.FindEntityType(typeof(Team))
            ?? throw new InvalidOperationException("Team entity type not found");

        var graph = BuildDependencyGraph(teamEntityType);
        var deletionOrder = GetDeletionOrder(graph);
        var collectedIds = new Dictionary<IEntityType, HashSet<Guid>>();

        AnsiConsole.MarkupLine($"[bold yellow]Deleting Team {teamId}[/]\n");
        AnsiConsole.MarkupLine("[grey]Deletion order:[/]");
        for (int i = 0; i < deletionOrder.Count; i++)
        {
            AnsiConsole.MarkupLine($"  [grey]{i + 1}. {deletionOrder[i].ClrType.Name}[/]");
        }
        AnsiConsole.WriteLine();

        // Delete in topological order (leaf nodes first, root last)
        foreach (var entityType in deletionOrder)
        {
            await DeleteEntitiesForTeamAsync(entityType, teamId, collectedIds);
        }

        await _context.SaveChangesAsync();
        AnsiConsole.MarkupLine($"\n[bold green]Team {teamId} deleted successfully[/]");
    }

    /// <summary>
    /// Returns entities in deletion order using Kahn's algorithm (topological sort).
    /// Leaf nodes (entities with no dependents) come first, root comes last.
    /// </summary>
    /// <param name="graph">Dependency graph where graph[A] = entities that depend on A</param>
    /// <returns>List of entity types in the order they should be deleted</returns>
    private List<IEntityType> GetDeletionOrder(Dictionary<IEntityType, HashSet<IEntityType>> graph)
    {
        var result = new List<IEntityType>();

        // Count how many entities depend on each entity (in-degree for deletion)
        // But we want to delete nodes that nothing depends on first
        // So we track "dependents count" - entities with 0 dependents are deleted first
        var dependentCounts = graph.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Count);

        // Start with entities that have no dependents
        var queue = new Queue<IEntityType>(graph.Keys.Where(e => dependentCounts[e] == 0));

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            result.Add(current);

            foreach (var (entity, dependents) in graph)
            {
                // Find all entities that depend on the current entity
                if (dependents.Contains(current))
                {
                    dependentCounts[entity]--;
                    if (dependentCounts[entity] == 0)
                        queue.Enqueue(entity);
                }
            }
        }

        // Check for cycles (if not all entities were processed)
        if (result.Count != graph.Count)
        {
            var missing = graph.Keys.Except(result).Select(e => e.ClrType.Name);
            throw new InvalidOperationException(
                $"Circular dependency detected. Could not order: {string.Join(", ", missing)}"
            );
        }

        return result;
    }

    /// <summary>
    /// Deletes all entities of the given type that belong to the specified team.
    /// For entities with IHasTeamId: queries by TeamId.
    /// For entities without IHasTeamId (e.g., User): uses IDs collected from referencing entities.
    /// Also collects IDs of referenced entities (via FKs) for later deletion.
    /// </summary>
    private async Task DeleteEntitiesForTeamAsync(
        IEntityType entityType,
        Guid teamId,
        Dictionary<IEntityType, HashSet<Guid>> collectedIds
    )
    {
        var clrType = entityType.ClrType;

        // Get DbSet via reflection
        var dbSet = _context
            .GetType()
            .GetMethod(nameof(DbContext.Set), Type.EmptyTypes)!
            .MakeGenericMethod(clrType)
            .Invoke(_context, null);

        if (dbSet == null)
        {
            AnsiConsole.MarkupLine($"[yellow]Warning: No DbSet found for {clrType.Name}[/]");
            return;
        }

        List<IHasId> entities;

        if (clrType == typeof(Team))
        {
            // Team: delete by teamId directly
            entities = await ((IQueryable<IHasId>)dbSet).Where(e => e.Id == teamId).ToListAsync();
        }
        else if (typeof(IHasTeamId).IsAssignableFrom(clrType))
        {
            // IHasTeamId: filter by TeamId
            entities = await ((IQueryable<IHasTeamId>)dbSet)
                .Where(e => e.TeamId == teamId)
                .Cast<IHasId>()
                .ToListAsync();

            // Collect IDs of entities this type references (via FKs)
            // So they can be deleted later
            CollectReferencedIds(entityType, entities, collectedIds);
        }
        else
        {
            // Non-IHasTeamId entity (e.g., User): use collected IDs from referencing entities
            if (!collectedIds.TryGetValue(entityType, out var ids) || ids.Count == 0)
                return;

            entities = await ((IQueryable<IHasId>)dbSet)
                .Where(e => ids.Contains(e.Id))
                .ToListAsync();
        }

        if (entities.Count > 0)
        {
            // Invoke pre-delete handler if one is registered
            await InvokePreDeleteHandlerAsync(clrType, teamId, entities);

            AnsiConsole.MarkupLine($"  Deleting {entities.Count} {clrType.Name}(s)...");
            _context.RemoveRange(entities);
        }
    }

    /// <summary>
    /// Invokes the pre-delete handler for the given entity type if one is registered.
    /// Handlers can perform external cleanup (S3, files, APIs) before entities are deleted.
    /// </summary>
    private async Task InvokePreDeleteHandlerAsync(Type clrType, Guid teamId, List<IHasId> entities)
    {
        var handlerType = typeof(IPreDeleteHandler<>).MakeGenericType(clrType);
        var handler = _serviceProvider.GetService(handlerType);

        if (handler == null)
            return;

        var method = handlerType.GetMethod(nameof(IPreDeleteHandler<object>.HandleAsync))!;

        // Cast entities to the correct type for the handler
        var castMethod = typeof(Enumerable)
            .GetMethod(nameof(Enumerable.Cast))!
            .MakeGenericMethod(clrType);
        var typedEntities = castMethod.Invoke(null, [entities]);

        await (Task)method.Invoke(handler, [teamId, typedEntities, CancellationToken.None])!;
    }

    /// <summary>
    /// Collects IDs of entities referenced by the given entities via foreign keys.
    /// This allows deletion of non-IHasTeamId entities (like User) that are referenced
    /// by team-owned entities.
    /// </summary>
    private void CollectReferencedIds(
        IEntityType entityType,
        List<IHasId> entities,
        Dictionary<IEntityType, HashSet<Guid>> collectedIds
    )
    {
        // Get all FKs from this entity type
        foreach (var fk in entityType.GetForeignKeys())
        {
            var principalEntityType = fk.PrincipalEntityType;

            // Skip if the principal implements IHasTeamId (it will be queried by TeamId)
            if (typeof(IHasTeamId).IsAssignableFrom(principalEntityType.ClrType))
                continue;

            // Skip Team itself
            if (principalEntityType.ClrType == typeof(Team))
                continue;

            // Get the FK property (e.g., UserId, CreatedByUserId)
            var fkProperty = fk.Properties.FirstOrDefault();
            if (fkProperty == null)
                continue;

            // Ensure we have a set for this principal entity type
            if (!collectedIds.ContainsKey(principalEntityType))
                collectedIds[principalEntityType] = [];

            // Extract FK values from the entities
            var propertyInfo = entityType.ClrType.GetProperty(fkProperty.Name);
            if (propertyInfo == null)
                continue;

            foreach (var entity in entities)
            {
                var fkValue = propertyInfo.GetValue(entity);
                if (fkValue is Guid guidValue)
                {
                    collectedIds[principalEntityType].Add(guidValue);
                }
            }
        }
    }
}

// Keep static helper for backwards compatibility with tests
public static class TreeWalker
{
    /// <summary>
    /// Builds a dependency graph starting from the root entity.
    /// The graph maps each entity to the set of entities that DEPEND ON it (have FK pointing to it).
    /// For deletion: graph[A] contains all entities that must be deleted BEFORE A can be deleted.
    /// </summary>
    /// <returns>
    ///     A dictionary where Key = entity, Value = entities that depend on Key (have FK to Key).
    ///     Ex. Team -> [TeamMember, Workspace, Project, ...] (these must be deleted before Team)
    /// </returns>
    public static Dictionary<IEntityType, HashSet<IEntityType>> BuildDependencyGraph(
        IEntityType root
    )
    {
        // Graph: Key = entity, Value = entities that depend on Key (have FK pointing to Key)
        // For deletion: to delete Key, first delete everything in Value
        var graph = new Dictionary<IEntityType, HashSet<IEntityType>>();
        var visited = new HashSet<IEntityType>();
        var queue = new Queue<IEntityType>();

        queue.Enqueue(root);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!visited.Add(current))
                continue;

            if (!graph.ContainsKey(current))
                graph[current] = [];

            // 1. Find entities that reference current (they have FK pointing TO current)
            //    These entities DEPEND ON current, so add them to current's dependents
            //    For deletion: the dependents must be deleted BEFORE current
            foreach (var fk in current.GetReferencingForeignKeys())
            {
                var dependent = fk.DeclaringEntityType;
                if (dependent == current)
                    continue;

                // Add dependent to current's list of dependents
                graph[current].Add(dependent);

                // Ensure dependent is in the graph
                if (!graph.ContainsKey(dependent))
                    graph[dependent] = [];

                queue.Enqueue(dependent);
            }

            // 2. Explore entities that current points TO (current has FK to them)
            //    We need to include these in the graph for completeness
            foreach (var fk in current.GetForeignKeys())
            {
                var principal = fk.PrincipalEntityType;
                if (principal == current)
                    continue; // skip self-reference

                // Ensure principal is in the graph
                if (!graph.ContainsKey(principal))
                    graph[principal] = [];

                // Add current as a dependent of principal
                graph[principal].Add(current);

                queue.Enqueue(principal);
            }
        }

        return graph;
    }
}

public interface IEntityDeletionService
{
    /// <summary>
    /// Builds a dependency graph starting from the root entity type.
    /// </summary>
    Dictionary<IEntityType, HashSet<IEntityType>> BuildDependencyGraph(IEntityType root);

    /// <summary>
    /// Deletes a team and all its dependent entities in the correct order.
    /// </summary>
    Task DeleteTeamAsync(Guid teamId);

    /// <summary>
    /// Prints the dependency graph for visualization.
    /// </summary>
    void PrintDependencyGraph(Type startingEntityType);
}
