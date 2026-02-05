using ef_walk_tree.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Task = System.Threading.Tasks.Task;

namespace ef_walk_tree.Data;

public static class Seed
{
    private static readonly string[] TeamNames =
    [
        "Acme Corp",
        "Globex Inc",
        "Initech",
        "Umbrella Co",
    ];
    private static readonly string[] WorkspaceNames =
    [
        "Engineering",
        "Marketing",
        "Sales",
        "Operations",
    ];
    private static readonly string[] ProjectNames =
    [
        "Backend API",
        "Frontend App",
        "Mobile App",
        "Data Pipeline",
    ];
    private static readonly string[] TaskTitles =
    [
        "Set up infrastructure",
        "Implement feature",
        "Write tests",
        "Deploy to prod",
    ];
    private static readonly string[] CalendarNames = ["Work", "Personal", "Meetings", "PTO"];

    public static async Task SeedDatabase()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json")
            .Build();

        var connectionString = config.GetConnectionString("DefaultConnection");

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var context = new AppDbContext(options);

        Console.WriteLine("Dropping database...");
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        var now = DateTime.UtcNow;

        var numberOfTeams = 1;

        // Create users (2 per team = 8 users for 4 teams)
        var users = Enumerable
            .Range(1, numberOfTeams * 2)
            .Select(i => new User
            {
                Id = Guid.NewGuid(),
                Email = $"user{i}@example.com",
                Name = $"User {i}",
                CreatedAt = now,
            })
            .ToList();
        context.Users.AddRange(users);

        var teams = new List<Team>();

        for (var i = 0; i < numberOfTeams; i++)
        {
            // Each team gets 2 unique users
            var teamUsers = users.Skip(i * 2).Take(2).ToList();
            var teamOwner = teamUsers[0];

            var team = new Team { Id = Guid.NewGuid(), Name = TeamNames[i] };
            context.Teams.Add(team);
            teams.Add(team);

            // Add team members (each user belongs to exactly one team)
            foreach (var user in teamUsers)
            {
                context.TeamMembers.Add(
                    new TeamMember
                    {
                        Id = Guid.NewGuid(),
                        UserId = user.Id,
                        TeamId = team.Id,
                        JoinedAt = now.AddDays(-20),
                    }
                );
            }

            // Create workspace
            var workspace = new Workspace
            {
                Id = Guid.NewGuid(),
                Name = WorkspaceNames[i],
                TeamId = team.Id,
                CreatedByUserId = teamOwner.Id,
                CreatedAt = now.AddDays(-25 + i),
            };
            context.Workspaces.Add(workspace);

            // Create 2 projects per workspace
            for (var p = 0; p < 2; p++)
            {
                var projectOwner = teamUsers[p % teamUsers.Count];
                var project = new Project
                {
                    Id = Guid.NewGuid(),
                    Name = $"{ProjectNames[(i + p) % ProjectNames.Length]} - {team.Name}",
                    WorkspaceId = workspace.Id,
                    TeamId = team.Id,
                    CreatedByUserId = projectOwner.Id,
                    CreatedAt = now.AddDays(-20 + p),
                };
                context.Projects.Add(project);

                // Create 3 tasks per project
                for (var t = 0; t < 3; t++)
                {
                    var taskOwner = teamUsers[t % teamUsers.Count];
                    context.Tasks.Add(
                        new ef_walk_tree.Models.Task
                        {
                            Id = Guid.NewGuid(),
                            Title = $"{TaskTitles[(p + t) % TaskTitles.Length]}",
                            Description = $"Task {t + 1} for {project.Name}",
                            ProjectId = project.Id,
                            TeamId = team.Id,
                            CreatedByUserId = taskOwner.Id,
                            CreatedAt = now.AddHours(-10 + t),
                        }
                    );
                }
            }

            // Create phone agent with form
            var phoneAgent = new PhoneAgent
            {
                Id = Guid.NewGuid(),
                Name = $"{team.Name} Support Agent",
                Description = $"Handles inquiries for {team.Name}",
                TeamId = team.Id,
                CreatedByUserId = teamOwner.Id,
                CreatedAt = now,
            };
            context.PhoneAgents.Add(phoneAgent);

            context.Forms.Add(
                new Form
                {
                    Id = Guid.NewGuid(),
                    Name = $"{team.Name} Intake Form",
                    Schema =
                        $$"""{"fields": [{"name": "issue", "type": "text"}, {"name": "team", "value": "{{team.Name}}"}]}""",
                    PhoneAgentId = phoneAgent.Id,
                    TeamId = team.Id,
                    CreatedByUserId = teamOwner.Id,
                    CreatedAt = now,
                }
            );

            // Create calendars (2 per user in the team)
            foreach (var user in teamUsers)
            {
                for (var c = 0; c < 2; c++)
                {
                    context.Calendars.Add(
                        new Calendar
                        {
                            Id = Guid.NewGuid(),
                            Name =
                                $"{CalendarNames[(teamUsers.IndexOf(user) * 2 + c) % CalendarNames.Length]}",
                            UserId = user.Id,
                            TeamId = team.Id,
                            CreatedByUserId = user.Id,
                            CreatedAt = now.AddDays(-5 + c),
                        }
                    );
                }
            }
        }

        await context.SaveChangesAsync();
        Console.WriteLine("Database seeded successfully!");

        Console.WriteLine($"  Users: {await context.Users.CountAsync()}");
        Console.WriteLine($"  Teams: {await context.Teams.CountAsync()}");
        Console.WriteLine($"  TeamMembers: {await context.TeamMembers.CountAsync()}");
        Console.WriteLine($"  Workspaces: {await context.Workspaces.CountAsync()}");
        Console.WriteLine($"  Projects: {await context.Projects.CountAsync()}");
        Console.WriteLine($"  Tasks: {await context.Tasks.CountAsync()}");
        Console.WriteLine($"  PhoneAgents: {await context.PhoneAgents.CountAsync()}");
        Console.WriteLine($"  Forms: {await context.Forms.CountAsync()}");
        Console.WriteLine($"  Calendars: {await context.Calendars.CountAsync()}");

        // Print example IDs
        Console.WriteLine();
        Console.WriteLine("Example IDs:");
        Console.WriteLine($"  UserId: {users[0].Id}");
        Console.WriteLine($"  TeamId: {teams[0].Id}");
    }
}
