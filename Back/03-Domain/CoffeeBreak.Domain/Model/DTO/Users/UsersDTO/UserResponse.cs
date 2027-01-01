using CoffeeBreak.Domain.Model.DTO.Common;

namespace CoffeeBreak.Domain.Model.DTO.Users.UsersDTO;

public class UserResponse
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get => $"{FirstName} {LastName}".Trim(); }
    public string Email { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string? MobilePhone { get; set; }
    public DateOnly? BirthDate { get; set; }
    /// <summary>Só os dígitos.</summary>
    public string? Cpf { get; set; }
    public bool MustChangePassword { get; set; }
    public bool IsAdmin { get; set; }
    /// <summary>Falso quando a conta está bloqueada.</summary>
    public bool IsActive { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public List<ItemDTO> Roles { get; set; } = [];
    public List<ItemDTO> Units { get; set; } = [];
    public List<ItemDTO> Teams { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedByName { get; set; }
    public byte[] Version { get; set; } = [];
}
