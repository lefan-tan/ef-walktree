namespace ef_walk_tree.Models;

public class PhoneAgent : EntityBase, IHasTeamId
{
    public required string Name { get; set; }
    public string? Description { get; set; }
    public Guid TeamId { get; set; }

    public Team Team { get; set; } = null!;
    public Form? Form { get; set; }
}
