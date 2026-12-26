namespace CoffeeBreak.Domain.Model.Entities.Security;

public class UserUnit
{
    public Guid UserId { get; set; }
    public User? User { get; set; } = null;
    public Guid UnitId { get; set; }
    public Unit? Unit { get; set; } = null;



    public DateTime CreatedAt { get; set; }
    public Guid CreatedById { get; set; }
    public User? CreatedBy { get; set; }
}
