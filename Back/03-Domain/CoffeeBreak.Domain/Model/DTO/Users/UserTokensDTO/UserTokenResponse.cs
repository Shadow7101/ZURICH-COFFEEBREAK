using CoffeeBreak.Domain.Model.Entities.Security;

namespace CoffeeBreak.Domain.Model.DTO.Users.UserTokensDTO;

public class UserTokenResponse
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public UserTokenType Type { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public int FailedAttempts { get; set; }
    public string? CreatedByIp { get; set; }
}
