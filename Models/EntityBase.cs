namespace ef_walk_tree.Models;

public abstract class EntityBase : IHasId
{
    public Guid Id { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public User? CreatedByUser { get; set; }
}
