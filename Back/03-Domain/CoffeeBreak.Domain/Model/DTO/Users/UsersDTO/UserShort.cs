namespace CoffeeBreak.Domain.Model.DTO.Users.UsersDTO;

public class UserShort
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    /// <summary>Falso quando a conta está bloqueada.</summary>
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
}
