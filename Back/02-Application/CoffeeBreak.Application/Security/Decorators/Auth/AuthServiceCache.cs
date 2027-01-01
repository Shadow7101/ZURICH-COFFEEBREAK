using CoffeeBreak.Application.Common;
using CoffeeBreak.Domain.Interfaces.Services.Security;
using CoffeeBreak.Domain.Model.DTO.Security.Auth;

namespace CoffeeBreak.Application.Security.Decorators.Auth;

/// <summary>
/// A autenticação grava em usuários e tokens sem passar pelos serviços de CRUD.
/// Invalida mesmo quando há erro, pois uma tentativa recusada também grava (ex.: login com senha errada).
/// </summary>
public class AuthServiceCache : IAuthService
{
    private readonly IAuthService _inner;
    private readonly DataCache _cache;

    public AuthServiceCache(IAuthService inner, DataCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public Task<SessionInfo?> GetSession(string token, CancellationToken cancellationToken)
        => _inner.GetSession(token, cancellationToken);

    // Sessões anônimas não aparecem em nenhuma listagem: não há o que invalidar.
    public Task<SessionTicket> StartAnonymousSession(string? ipAddress, CancellationToken cancellationToken)
        => _inner.StartAnonymousSession(ipAddress, cancellationToken);

    public Task<SessionTicket> Login(LoginRequest request, Guid? currentSessionId, string? ipAddress, CancellationToken cancellationToken)
        => Changing(() => _inner.Login(request, currentSessionId, ipAddress, cancellationToken));

    public Task Logout(Guid sessionId, CancellationToken cancellationToken)
        => Changing(() => _inner.Logout(sessionId, cancellationToken));

    public Task ForgotPassword(ForgotPasswordRequest request, string? ipAddress, CancellationToken cancellationToken)
        => Changing(() => _inner.ForgotPassword(request, ipAddress, cancellationToken));

    public Task VerifyResetCode(VerifyResetCodeRequest request, CancellationToken cancellationToken)
        => Changing(() => _inner.VerifyResetCode(request, cancellationToken));

    public Task ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
        => Changing(() => _inner.ResetPassword(request, cancellationToken));

    public Task<SessionTicket> ChangePassword(Guid userId, ChangePasswordRequest request, string? ipAddress, CancellationToken cancellationToken)
        => Changing(() => _inner.ChangePassword(userId, request, ipAddress, cancellationToken));

    public Task<AuthUser?> GetCurrentUser(Guid userId, CancellationToken cancellationToken)
        => _inner.GetCurrentUser(userId, cancellationToken);

    public Task<ProfileResponse> GetProfile(Guid userId, CancellationToken cancellationToken)
        => _inner.GetProfile(userId, cancellationToken);

    // O nome aparece também em outras listagens (ex.: quem criou o pedido): invalida tudo, como o CRUD.
    public Task UpdateProfile(Guid userId, ProfileRequest request, CancellationToken cancellationToken)
        => _cache.Write(() => _inner.UpdateProfile(userId, request, cancellationToken));

    private async Task<T> Changing<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        finally
        {
            _cache.InvalidateSessionData();
        }
    }

    private Task Changing(Func<Task> action)
        => Changing(async () =>
        {
            await action();
            return true;
        });
}
