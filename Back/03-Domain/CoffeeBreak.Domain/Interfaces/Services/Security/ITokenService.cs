using CoffeeBreak.Domain.Model.Entities.Security;

namespace CoffeeBreak.Domain.Interfaces.Services.Security;

public interface ITokenService
{
    TimeSpan RefreshTokenLifetime { get; }
    (string Token, DateTime ExpiresAt) CreateAccessToken(User user);
}
