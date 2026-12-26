using CoffeeBreak.Domain.Model.DTO.Security.Auth;

namespace CoffeeBreak.Domain.Interfaces.Services.Security;

public interface IAuthService
{
    Task<AuthResponse> Login(LoginRequest request, string? ipAddress, CancellationToken cancellationToken);
    Task<AuthResponse> Refresh(RefreshTokenRequest request, string? ipAddress, CancellationToken cancellationToken);
    Task Logout(RefreshTokenRequest request, CancellationToken cancellationToken);
    Task ForgotPassword(ForgotPasswordRequest request, string? ipAddress, CancellationToken cancellationToken);
    Task ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken);
    Task<AuthResponse> ChangePassword(Guid userId, ChangePasswordRequest request, string? ipAddress, CancellationToken cancellationToken);
    Task<AuthUser?> GetCurrentUser(Guid userId, CancellationToken cancellationToken);
}
