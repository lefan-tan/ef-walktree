# EF Walk Tree - Entity Deletion Service

A spike project demonstrating GDPR-compliant team deletion using EF Core's `IModel` metadata API to walk the entity graph and determine the correct deletion order based on foreign key relationships.

## How It Works

The service uses EF Core's `IModel` to introspect entity relationships at runtime:

1. **Build Dependency Graph**: Walk the entity model using `GetReferencingForeignKeys()` and `GetForeignKeys()` to build a graph where `graph[A]` = entities that depend on A (have FK pointing to A)

2. **Recursive Deletion**: To delete entity A, first recursively delete all dependents in `graph[A]`, then delete A itself

### Example Dependency Graph

```
Team (7 dependents)
  └─ TeamMember
  └─ Workspace
  └─ Project
  └─ Task
  └─ PhoneAgent
  └─ Form
  └─ Calendar
Project (1 dependents)
  └─ Task
PhoneAgent (1 dependents)
  └─ Form
```

## Getting Started

1. Start postgres container - `docker compose -f docker-compose.yml up -d`
2. Stop postgres - `docker compose down`
3. Seed the database - `dotnet run -- seed`

## CLI Commands

| Command | Description |
|---------|-------------|
| `dotnet run -- seed` | Seed the database with sample data |
| `dotnet run -- walk-tree` | Print the dependency graph for Team |
| `dotnet run -- delete-team --team-id <guid>` | Delete a team and all its data |

## Useful Database Commands

### Connect to PostgreSQL via PSQL

```bash
# Connect to the database
docker exec -it ef-walktree-postgres-1 psql -U postgres -d efwalktree

# Then inside psql:
\dt                     # List all tables
\d "Users"              # Describe Users table structure
\d+ "Users"             # Detailed table info (with sizes)

# Query data
SELECT * FROM "Users";
SELECT * FROM "Teams";
SELECT * FROM "Projects";
SELECT * FROM "Tasks";

# Count rows
SELECT COUNT(*) FROM "Users";

# Exit psql
\q
```
