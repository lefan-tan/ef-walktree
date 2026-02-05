# EF Walk Tree - Entity Deletion Service

A spike project demonstrating GDPR-compliant team deletion using EF Core's `IModel` metadata API to walk the entity graph and determine the correct deletion order based on foreign key relationships.

## How It Works

The `EntityDeletionService` uses EF Core's `IModel` to introspect entity relationships at runtime:

1. **Build Dependency Graph**: Walks the entity model using `GetReferencingForeignKeys()` and `GetForeignKeys()` to build a graph where `graph[A]` = entities that depend on A (have FK pointing to A)

2. **Topological Sort**: Uses Kahn's algorithm to determine the correct deletion order - leaf nodes (entities with no dependents) are deleted first, working up to the root

3. **Smart ID Collection**: For entities without `IHasTeamId` (like `User`), the service collects IDs from referencing entities via FK properties, enabling deletion of indirectly related data

4. **Pre-Delete Handlers**: Before deleting entities, invokes `IPreDeleteHandler<TEntity>` implementations to clean up external resources (S3, files, APIs, etc.)

### Flow Diagram

```
┌─────────────────────────────────────────────────────────────────────────┐
│                         DeleteTeamAsync(teamId)                         │
└─────────────────────────────────┬───────────────────────────────────────┘
                                  │
                                  ▼
┌─────────────────────────────────────────────────────────────────────────┐
│                      1. BUILD DEPENDENCY GRAPH                          │
│  ┌────────────────────────────────────────────────────────────────────┐ │
│  │  Walk IModel metadata:                                             │ │
│  │    • GetReferencingForeignKeys() → find entities that depend on A  │ │
│  │    • GetForeignKeys() → find entities that A depends on            │ │
│  │                                                                    │ │
│  │  Result: graph[A] = set of entities that must be deleted before A  │ │
│  └────────────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────┬───────────────────────────────────────┘
                                  │
                                  ▼
┌─────────────────────────────────────────────────────────────────────────┐
│                   2. TOPOLOGICAL SORT (Kahn's Algorithm)                │
│  ┌────────────────────────────────────────────────────────────────────┐ │
│  │  Order entities for deletion:                                      │ │
│  │    • Start with leaf nodes (0 dependents)                          │ │
│  │    • Work up to root nodes                                         │ │
│  │                                                                    │ │
│  │  Result: [Calendar, Form, Task, TeamMember, PhoneAgent, ...]       │ │
│  └────────────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────┬───────────────────────────────────────┘
                                  │
                                  ▼
┌─────────────────────────────────────────────────────────────────────────┐
│                    3. DELETE IN ORDER (for each entity type)            │
│  ┌────────────────────────────────────────────────────────────────────┐ │
│  │                                                                    │ │
│  │    ┌─────────────────────────────────────────────────────────┐     │ │
│  │    │  Query entities to delete:                              │     │ │
│  │    │    • IHasTeamId? → WHERE TeamId = @teamId               │     │ │
│  │    │    • Otherwise   → WHERE Id IN @collectedIds            │     │ │
│  │    └──────────────────────────┬──────────────────────────────┘     │ │
│  │                               │                                    │ │
│  │                               ▼                                    │ │
│  │    ┌─────────────────────────────────────────────────────────┐     │ │
│  │    │  Collect FK IDs for non-IHasTeamId entities             │     │ │
│  │    │    • e.g., TeamMember.UserId → collect for User         │     │ │
│  │    └──────────────────────────┬──────────────────────────────┘     │ │
│  │                               │                                    │ │
│  │                               ▼                                    │ │
│  │    ┌─────────────────────────────────────────────────────────┐     │ │
│  │    │  IPreDeleteHandler<TEntity>.HandleAsync()               │     │ │
│  │    │    • Clean up S3 objects, files, external APIs, etc.    │     │ │
│  │    │    • Runs BEFORE database deletion                      │     │ │
│  │    └──────────────────────────┬──────────────────────────────┘     │ │
│  │                               │                                    │ │
│  │                               ▼                                    │ │
│  │    ┌─────────────────────────────────────────────────────────┐     │ │
│  │    │  context.RemoveRange(entities)                          │     │ │
│  │    └─────────────────────────────────────────────────────────┘     │ │
│  │                                                                    │ │
│  └────────────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────┬───────────────────────────────────────┘
                                  │
                                  ▼
┌─────────────────────────────────────────────────────────────────────────┐
│                         4. SaveChangesAsync()                           │
└─────────────────────────────────────────────────────────────────────────┘
```

### Entity Model

```
Team
├── TeamMember (has UserId → User)
├── Workspace (has CreatedByUserId → User)
├── Project (has CreatedByUserId → User)
│   └── Task (has CreatedByUserId → User)
├── PhoneAgent
│   └── Form
├── Calendar (has UserId → User)
└── User (collected via FK references)
```

### Dependency Graph

```
Team (7 dependents)
  └─ Calendar
  └─ Form
  └─ PhoneAgent
  └─ Project
  └─ Task
  └─ TeamMember
  └─ Workspace
Calendar (0 dependents)
Form (0 dependents)
PhoneAgent (1 dependents)
  └─ Form
Project (1 dependents)
  └─ Task
Task (0 dependents)
TeamMember (0 dependents)
Workspace (1 dependents)
  └─ Project
User (7 dependents)
  └─ Calendar
  └─ Form
  └─ PhoneAgent
  └─ Project
  └─ Task
  └─ TeamMember
  └─ Workspace
```

### Deletion Order (Topological Sort)

When deleting a team, entities are deleted in this order:

1. Calendar, Form, Task, TeamMember (leaf nodes - 0 dependents)
2. PhoneAgent, Project (depend on leaf nodes)
3. Workspace (depends on Project)
4. User, Team (roots - everything depends on them)

## Getting Started

```bash
# Start PostgreSQL container
docker compose up -d

# Seed the database
dotnet run -- seed

# Stop PostgreSQL
docker compose down
```

## CLI Commands

| Command | Description |
|---------|-------------|
| `dotnet run -- seed` | Seed the database with sample data |
| `dotnet run -- walk-tree` | Print the dependency graph for Team |
| `dotnet run -- delete-team` | Delete the first team (with confirmation) |
| `dotnet run -- delete-team --team-id <guid>` | Delete a specific team and all its data |

## Useful Database Commands

This helps with inspecting your database state

```bash
# Connect to the database
docker exec -it ef-walktree-postgres-1 psql -U postgres -d efwalktree

# Inside psql:
\dt                     # List all tables
\d "Users"              # Describe table structure
SELECT * FROM "Teams";  # Query data
\q                      # Exit
```
