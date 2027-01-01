using CoffeeBreak.Domain.Model.DTO.Security.Auth;

namespace CoffeeBreak.Domain.Interfaces.Services.Security;

public interface IAuthService
{
    /// <summary>Sessão do cookie, se ainda válida. Renova o prazo de inatividade.</summary>
    Task<SessionInfo?> GetSession(string token, CancellationToken cancellationToken);
    Task<SessionTicket> StartAnonymousSession(string? ipAddress, CancellationToken cancellationToken);
    Task<SessionTicket> Login(LoginRequest request, Guid? currentSessionId, string? ipAddress, CancellationToken cancellationToken);
    Task Logout(Guid sessionId, CancellationToken cancellationToken);
    Task ForgotPassword(ForgotPasswordRequest request, string? ipAddress, CancellationToken cancellationToken);
    /// <summary>Confere o código sem consumi-lo. O erro conta para o limite de tentativas.</summary>
    Task VerifyResetCode(VerifyResetCodeRequest request, CancellationToken cancellationToken);
    Task ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken);
    Task<SessionTicket> ChangePassword(Guid userId, ChangePasswordRequest request, string? ipAddress, CancellationToken cancellationToken);
    Task<AuthUser?> GetCurrentUser(Guid userId, CancellationToken cancellationToken);
    /// <summary>Dados do próprio usuário, sem exigir privilégio em /users.</summary>
    Task<ProfileResponse> GetProfile(Guid userId, CancellationToken cancellationToken);
    Task UpdateProfile(Guid userId, ProfileRequest request, CancellationToken cancellationToken);
}
