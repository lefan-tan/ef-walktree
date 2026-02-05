using System.CommandLine;
using ef_walk_tree;
using ef_walk_tree.Data;
using ef_walk_tree.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

// Build configuration
var config = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json")
    .Build();

var connectionString = config.GetConnectionString("DefaultConnection");

// Setup DI container
var services = new ServiceCollection();
services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
services.AddScoped<IEntityDeletionService, EntityDeletionService>();

var serviceProvider = services.BuildServiceProvider();

// Commands
Command seedCommand = new("seed", "Seed the database");
Command walkTreeCommand = new("walk-tree", "Print the dependency graph for Team");
Command deleteTeamCommand = new("delete-team", "Delete a team and all its data");

var teamIdOption = new Option<Guid>("--team-id");
teamIdOption.Description = "The ID of the team to delete";
teamIdOption.Required = true;
deleteTeamCommand.Options.Add(teamIdOption);

var rootCommand = new RootCommand { };
rootCommand.Subcommands.Add(seedCommand);
rootCommand.Subcommands.Add(walkTreeCommand);
rootCommand.Subcommands.Add(deleteTeamCommand);

seedCommand.SetAction(
    async (parseResult) =>
    {
        await Seed.SeedDatabase();
    }
);

walkTreeCommand.SetAction(
    (parseResult) =>
    {
        using var scope = serviceProvider.CreateScope();
        var deletionService = scope.ServiceProvider.GetRequiredService<IEntityDeletionService>();
        deletionService.PrintDependencyGraph(typeof(Team));
    }
);

deleteTeamCommand.SetAction(
    async (parseResult) =>
    {
        var teamId = parseResult.GetValue(teamIdOption);

        using var scope = serviceProvider.CreateScope();
        var deletionService = scope.ServiceProvider.GetRequiredService<IEntityDeletionService>();

        if (teamId == Guid.Empty)
        {
            // Get default team id from the database
            var defaultTeam = await scope
                .ServiceProvider.GetRequiredService<AppDbContext>()
                .Teams.FirstOrDefaultAsync();

            if (defaultTeam == null)
            {
                AnsiConsole.MarkupLine("[red]No default team found.[/]");
                return;
            }

            teamId = defaultTeam.Id;
        }

        // Confirm deletion
        var confirm = AnsiConsole.Confirm(
            $"[yellow]Are you sure you want to delete team {teamId} and ALL its data?[/]",
            false
        );
        if (!confirm)
        {
            AnsiConsole.MarkupLine("[grey]Deletion cancelled.[/]");
            return;
        }

        await deletionService.DeleteTeamAsync(teamId);
    }
);

ParseResult parseResult = rootCommand.Parse(args);
await parseResult.InvokeAsync();
