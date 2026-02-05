namespace ef_walk_tree.Models;

public class User : EntityBase
{
    public required string Email { get; set; }
    public required string Name { get; set; }

    // Navigation properties
    public ICollection<TeamMember> TeamMembers { get; set; } = [];
    public ICollection<Workspace> CreatedWorkspaces { get; set; } = [];
    public ICollection<Project> CreatedProjects { get; set; } = [];
    public ICollection<Task> CreatedTasks { get; set; } = [];
    public ICollection<Calendar> Calendars { get; set; } = [];
}
