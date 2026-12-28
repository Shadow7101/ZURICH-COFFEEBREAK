namespace CoffeeBreak.Domain.Model.DTO.Users.UserUnitsDTO;

public class UserUnitResponse
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public Guid UnitId { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
}
