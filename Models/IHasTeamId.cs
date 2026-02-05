namespace ef_walk_tree.Models;

public interface IHasTeamId
{
    Guid TeamId { get; set; }
    Team Team { get; set; }
}
