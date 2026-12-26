namespace CoffeeBreak.Domain.Model.Entities.Security;


public class UserTeam
{
    public Guid UserId { get; set; }
    public User? User { get; set; } = null;
    public Guid TeamId { get; set; }
    public Team? Team { get; set; } = null;



    public DateTime CreatedAt { get; set; }
    public Guid CreatedById { get; set; }
    public User? CreatedBy { get; set; }
}
