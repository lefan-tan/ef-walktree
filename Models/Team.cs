namespace ef_walk_tree.Models;

public class Team : IHasId
{
    public Guid Id { get; set; }
    public required string Name { get; set; }

    public ICollection<TeamMember> TeamMembers { get; set; } = [];
    public ICollection<Workspace> Workspaces { get; set; } = [];
    public ICollection<Project> Projects { get; set; } = [];

    // Test case where the declaration is only one way from Task -> Team
    // public ICollection<Task> Tasks { get; set; } = [];
    public ICollection<PhoneAgent> PhoneAgents { get; set; } = [];
    public ICollection<Form> Forms { get; set; } = [];
    public ICollection<Calendar> Calendars { get; set; } = [];
}
