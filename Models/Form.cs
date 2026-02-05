namespace ef_walk_tree.Models;

public class Form : EntityBase, IHasTeamId
{
    public required string Name { get; set; }
    public string? Schema { get; set; }
    public Guid PhoneAgentId { get; set; }
    public Guid TeamId { get; set; }

    public PhoneAgent PhoneAgent { get; set; } = null!;
    public Team Team { get; set; } = null!;
}
