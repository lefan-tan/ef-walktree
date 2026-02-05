namespace ef_walk_tree.Models;

public class Workspace : EntityBase, IHasTeamId
{
    public required string Name { get; set; }
    public Guid TeamId { get; set; }

    public Team Team { get; set; } = null!;
    public ICollection<Project> Projects { get; set; } = [];
}
