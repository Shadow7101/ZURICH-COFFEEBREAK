using CoffeeBreak.API.Security;
using CoffeeBreak.Domain.Interfaces.Services.Security;
using CoffeeBreak.Domain.Model.DTO.Security.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CoffeeBreak.API.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuthController(IAuthService auth) : ControllerBase
{
    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>Substitui a sessão atual (anônima ou não) por uma nova, com novo token CSRF.</summary>
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting(RateLimits.Auth)]
    public async Task<AuthResponse> Login(LoginRequest request, CancellationToken cancellationToken)
        => SignIn(await auth.Login(request, HttpContext.GetSession()?.Id, ClientIp, cancellationToken));

    [HttpPost("logout"), AllowAnonymous, EnableRateLimiting(RateLimits.Auth)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await auth.Logout(HttpContext.GetSession()!.Id, cancellationToken); // o middleware de CSRF exige a sessão
        SessionCookie.Delete(Response);
        return NoContent();
    }

    /// <summary>A resposta é sempre 202, exista ou não o e-mail.</summary>
    [HttpPost("forgot-password"), AllowAnonymous, EnableRateLimiting(RateLimits.PasswordReset)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await auth.ForgotPassword(request, ClientIp, cancellationToken);
        return Accepted(new { message = "Se o e-mail estiver cadastrado, você receberá um código." });
    }

    /// <summary>Confere o código sem consumi-lo, antes de pedir a senha nova.</summary>
    [HttpPost("verify-reset-code"), AllowAnonymous, EnableRateLimiting(RateLimits.Auth)]
    public async Task<IActionResult> VerifyResetCode(VerifyResetCodeRequest request, CancellationToken cancellationToken)
    {
        await auth.VerifyResetCode(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("reset-password"), AllowAnonymous, EnableRateLimiting(RateLimits.PasswordReset)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await auth.ResetPassword(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("change-password"), Authorize, EnableRateLimiting(RateLimits.Auth)]
    public async Task<AuthResponse> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
        => SignIn(await auth.ChangePassword(User.GetUserId(), request, ClientIp, cancellationToken));

    [HttpGet("me"), Authorize]
    public async Task<ActionResult<AuthUser>> Me(CancellationToken cancellationToken)
    {
        var user = await auth.GetCurrentUser(User.GetUserId(), cancellationToken);
        return user == null ? Unauthorized() : user;
    }

    [HttpGet("profile"), Authorize(Policy = Policies.PasswordChanged)]
    public Task<ProfileResponse> Profile(CancellationToken cancellationToken)
        => auth.GetProfile(User.GetUserId(), cancellationToken);

    /// <summary>Sempre o próprio usuário da sessão: não há id na rota.</summary>
    [HttpPut("profile"), Authorize(Policy = Policies.PasswordChanged)]
    public async Task<IActionResult> UpdateProfile(ProfileRequest request, CancellationToken cancellationToken)
    {
        await auth.UpdateProfile(User.GetUserId(), request, cancellationToken);
        return NoContent();
    }

    private AuthResponse SignIn(SessionTicket session)
    {
        SessionCookie.Write(Response, session.Token);
        return new AuthResponse { CsrfToken = session.CsrfToken, ExpiresAt = session.ExpiresAt, User = session.User! };
    }
}
