using System.ComponentModel.DataAnnotations;

namespace CoffeeBreak.Domain.Model.DTO.Users.UserUnitsDTO;

public class UserUnitRequest
{
    [Required]
    public Guid UserId { get; set; }
    [Required]
    public Guid UnitId { get; set; }
}
