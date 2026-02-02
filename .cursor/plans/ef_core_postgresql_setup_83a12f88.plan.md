---
name: EF Core PostgreSQL Setup
overview: Set up EF Core with PostgreSQL via Docker Compose, creating a SAAS-style entity model with Users, Teams, Workspaces, Projects, and Tasks with proper FK relationships.
todos:
  - id: docker-compose
    content: Create docker-compose.yml with PostgreSQL 16 container
    status: pending
  - id: update-csproj
    content: Add EF Core and Npgsql packages to ef-walk-tree.csproj
    status: pending
  - id: create-entities
    content: "Create entity models: User, Team, TeamMember, Workspace, Project, TaskItem"
    status: pending
  - id: create-dbcontext
    content: Create AppDbContext with DbSets and relationship configuration
    status: pending
  - id: add-config
    content: Add appsettings.json with PostgreSQL connection string
    status: pending
  - id: create-program
    content: Create Program.cs with basic setup to test DbContext
    status: pending
isProject: false
---

# EF Core PostgreSQL SAAS Setup

## Entity Relationship Diagram

```mermaid
erDiagram
    User ||--o{ TeamMember : "has"
    Team ||--o{ TeamMember : "has"
    Team ||--o{ Workspace : "owns"
    Workspace ||--o{ Project : "contains"
    Project ||--o{ Task : "contains"
    User ||--o{ Workspace : "created"
    User ||--o{ Project : "created"
    User ||--o{ Task : "created"

    User {
        Guid Id PK
        string Email
        string Name
        DateTime CreatedAt
    }

    Team {
        Guid Id PK
        string Name
        DateTime CreatedAt
    }

    TeamMember {
        Guid Id PK
        Guid UserId FK
        Guid TeamId FK
        DateTime JoinedAt
    }

    Workspace {
        Guid Id PK
        string Name
        Guid TeamId FK
        Guid CreatedByUserId FK
        DateTime CreatedAt
    }

    Project {
        Guid Id PK
        string Name
        Guid WorkspaceId FK
        Guid CreatedByUserId FK
        DateTime CreatedAt
    }

    Task {
        Guid Id PK
        string Title
        string Description
        Guid ProjectId FK
        Guid CreatedByUserId FK
        DateTime CreatedAt
    }
```



## 1. Docker Compose for PostgreSQL

Create `docker-compose.yml` at project root:

```yaml
services:
  postgres:
    image: postgres:16
    environment:
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
      POSTGRES_DB: efwalktree
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data

volumes:
  postgres_data:
```

## 2. Update Project Dependencies

Modify [ef-walk-tree.csproj](ef-walk-tree.csproj) to add EF Core packages:

- `Microsoft.EntityFrameworkCore` - Core EF functionality
- `Npgsql.EntityFrameworkCore.PostgreSQL` - PostgreSQL provider
- `Microsoft.EntityFrameworkCore.Design` - For migrations tooling

## 3. Create Entity Models

Create a `Models/` directory with the following entities:


| File                   | Purpose                                                |
| ---------------------- | ------------------------------------------------------ |
| `Models/User.cs`       | User entity with Id, Email, Name, CreatedAt            |
| `Models/Team.cs`       | Team entity with navigation to TeamMembers, Workspaces |
| `Models/TeamMember.cs` | Junction table linking User and Team                   |
| `Models/Workspace.cs`  | Workspace belonging to Team, created by User           |
| `Models/Project.cs`    | Project belonging to Workspace, created by User        |
| `Models/Task.cs`       | Task belonging to Project, created by User             |


## 4. Create DbContext

Create `Data/AppDbContext.cs`:

- Define DbSets for all entities
- Configure relationships in `OnModelCreating`
- Set up proper FK constraints with appropriate delete behavior (Restrict for CreatedByUserId to prevent cascade conflicts)

## 5. Configuration

Create `appsettings.json` with connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=efwalktree;Username=postgres;Password=postgres"
  }
}
```

## Key Design Decisions

- **GUIDs for PKs**: Using `Guid` for primary keys (standard for distributed SAAS apps)
- **Delete Behavior**: `Restrict` on CreatedByUserId FKs to prevent cascade delete conflicts; `Cascade` on ownership relationships (Team->Workspace->Project->Task)
- **Naming**: Using `TaskItem` instead of `Task` to avoid collision with `System.Threading.Tasks.Task`

