namespace ef_walk_tree.Models;

public class Project : EntityBase, IHasTeamId
{
    public required string Name { get; set; }
    public Guid WorkspaceId { get; set; }
    public Guid TeamId { get; set; }

    public Workspace Workspace { get; set; } = null!;
    public Team Team { get; set; } = null!;
    public ICollection<Task> Tasks { get; set; } = [];
}
