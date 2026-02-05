using ef_walk_tree.Data;
using ef_walk_tree.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Spectre.Console;

namespace ef_walk_tree;

public class TreeWalkerTests
{
    private static AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public void BuildDependencyGraph_FromTeam_IncludesAllRelatedEntities()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var model = context.Model;
        var teamEntity = model.FindEntityType(typeof(Team))!;

        // Act
        var graph = TreeWalker.BuildDependencyGraph(teamEntity);

        // Assert - All these entities should be in the graph
        var entityNames = graph.Keys.Select(e => e.ClrType.Name).ToHashSet();

        Assert.Contains("Team", entityNames);
        Assert.Contains("TeamMember", entityNames);
        Assert.Contains("Workspace", entityNames);
        Assert.Contains("Project", entityNames);
        Assert.Contains("Task", entityNames);
        Assert.Contains("PhoneAgent", entityNames);
        Assert.Contains("Form", entityNames);
        Assert.Contains("Calendar", entityNames);
        Assert.Contains("User", entityNames); // Discovered via TeamMember -> User
    }

    [Fact]
    public void BuildDependencyGraph_Team_HasCorrectDependents()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var model = context.Model;
        var teamEntity = model.FindEntityType(typeof(Team))!;

        // Act
        var graph = TreeWalker.BuildDependencyGraph(teamEntity);

        // Assert - These entities depend on Team (must be deleted before Team)
        var teamDependents = graph[teamEntity].Select(e => e.ClrType.Name).ToHashSet();

        Assert.Contains("TeamMember", teamDependents);
        Assert.Contains("Workspace", teamDependents);
        Assert.Contains("Project", teamDependents);
        Assert.Contains("Task", teamDependents);
        Assert.Contains("PhoneAgent", teamDependents);
        Assert.Contains("Form", teamDependents);
        Assert.Contains("Calendar", teamDependents);
    }

    [Fact]
    public void BuildDependencyGraph_User_HasCorrectDependents()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var model = context.Model;
        var teamEntity = model.FindEntityType(typeof(Team))!;

        // Act
        var graph = TreeWalker.BuildDependencyGraph(teamEntity);

        // Assert - These entities depend on User (have FK to User)
        var userEntity = graph.Keys.First(e => e.ClrType.Name == "User");
        var userDependents = graph[userEntity].Select(e => e.ClrType.Name).ToHashSet();

        Assert.Contains("TeamMember", userDependents); // TeamMember.UserId -> User
        Assert.Contains("Calendar", userDependents); // Calendar.UserId -> User
    }

    [Fact]
    public void BuildDependencyGraph_Project_HasTaskAsDependent()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var model = context.Model;
        var teamEntity = model.FindEntityType(typeof(Team))!;

        // Act
        var graph = TreeWalker.BuildDependencyGraph(teamEntity);

        // Assert - Task depends on Project (must delete Tasks before Project)
        var projectEntity = graph.Keys.First(e => e.ClrType.Name == "Project");
        var projectDependents = graph[projectEntity].Select(e => e.ClrType.Name).ToHashSet();

        Assert.Contains("Task", projectDependents);
    }

    [Fact]
    public void BuildDependencyGraph_PhoneAgent_HasFormAsDependent()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var model = context.Model;
        var teamEntity = model.FindEntityType(typeof(Team))!;

        // Act
        var graph = TreeWalker.BuildDependencyGraph(teamEntity);

        // Assert - Form depends on PhoneAgent (must delete Forms before PhoneAgent)
        var phoneAgentEntity = graph.Keys.First(e => e.ClrType.Name == "PhoneAgent");
        var phoneAgentDependents = graph[phoneAgentEntity].Select(e => e.ClrType.Name).ToHashSet();

        Assert.Contains("Form", phoneAgentDependents);
    }

    [Fact]
    public void BuildDependencyGraph_Workspace_HasProjectAsDependent()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var model = context.Model;
        var teamEntity = model.FindEntityType(typeof(Team))!;

        // Act
        var graph = TreeWalker.BuildDependencyGraph(teamEntity);

        // Assert - Project depends on Workspace (must delete Projects before Workspace)
        var workspaceEntity = graph.Keys.First(e => e.ClrType.Name == "Workspace");
        var workspaceDependents = graph[workspaceEntity].Select(e => e.ClrType.Name).ToHashSet();

        Assert.Contains("Project", workspaceDependents);
    }

    [Fact]
    public void BuildDependencyGraph_Task_HasNoDependents()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var model = context.Model;
        var teamEntity = model.FindEntityType(typeof(Team))!;

        // Act
        var graph = TreeWalker.BuildDependencyGraph(teamEntity);

        // Assert - Task is a leaf node (nothing depends on it)
        var taskEntity = graph.Keys.First(e => e.ClrType.Name == "Task");
        var taskDependents = graph[taskEntity];

        Assert.Empty(taskDependents);
    }
}
