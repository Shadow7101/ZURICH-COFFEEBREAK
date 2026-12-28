using System.ComponentModel.DataAnnotations;

namespace CoffeeBreak.Domain.Model.DTO.Users.UserRolesDTO;

public class UserRoleRequest
{
    [Required]
    public Guid UserId { get; set; }
    [Required]
    public Guid RoleId { get; set; }
}
