namespace ef_walk_tree.Models;

// A Join table to test Many-to-Many relationships
public class TeamMember : IHasId, IHasTeamId
{
    public Guid UserId { get; set; }
    public Guid TeamId { get; set; }
    public DateTime JoinedAt { get; set; }

    public User User { get; set; } = null!;
    public Team Team { get; set; } = null!;
    public Guid Id { get; set; }
}
