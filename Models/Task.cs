namespace ef_walk_tree.Models;

public class Task : EntityBase, IHasTeamId
{
    public required string Title { get; set; }
    public string? Description { get; set; }
    public Guid ProjectId { get; set; }
    public Guid TeamId { get; set; }

    // Navigation properties
    public Project Project { get; set; } = null!;
    public Team Team { get; set; } = null!;
}
