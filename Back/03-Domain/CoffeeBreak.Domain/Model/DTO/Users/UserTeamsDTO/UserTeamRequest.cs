using System.ComponentModel.DataAnnotations;

namespace CoffeeBreak.Domain.Model.DTO.Users.UserTeamsDTO;

public class UserTeamRequest
{
    [Required]
    public Guid UserId { get; set; }
    [Required]
    public Guid TeamId { get; set; }
}
