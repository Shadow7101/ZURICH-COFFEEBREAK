namespace CoffeeBreak.Domain.Model.DTO.Users.UserTeamsDTO;

public class UserTeamResponse
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public Guid TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
}
