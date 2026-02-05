namespace ef_walk_tree.Models;

public class Calendar : EntityBase, IHasTeamId
{
    public required string Name { get; set; }

    // Foreign keys
    public Guid UserId { get; set; }
    public Guid TeamId { get; set; }

    // Navigation properties
    public User User { get; set; } = null!;
    public Team Team { get; set; } = null!;
}
