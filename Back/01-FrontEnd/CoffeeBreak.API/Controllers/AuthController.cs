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
public class AuthController(IAuthService auth) : ControllerBase
{
    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpPost("login"), AllowAnonymous, EnableRateLimiting(RateLimits.Auth)]
    public Task<AuthResponse> Login(LoginRequest request, CancellationToken cancellationToken)
        => auth.Login(request, ClientIp, cancellationToken);

    [HttpPost("refresh"), AllowAnonymous, EnableRateLimiting(RateLimits.Auth)]
    public Task<AuthResponse> Refresh(RefreshTokenRequest request, CancellationToken cancellationToken)
        => auth.Refresh(request, ClientIp, cancellationToken);

    [HttpPost("logout"), AllowAnonymous, EnableRateLimiting(RateLimits.Auth)]
    public async Task<IActionResult> Logout(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        await auth.Logout(request, cancellationToken);
        return NoContent();
    }

    /// <summary>A resposta é sempre 202, exista ou não o e-mail.</summary>
    [HttpPost("forgot-password"), AllowAnonymous, EnableRateLimiting(RateLimits.PasswordReset)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await auth.ForgotPassword(request, ClientIp, cancellationToken);
        return Accepted(new { message = "Se o e-mail estiver cadastrado, você receberá um código." });
    }

    [HttpPost("reset-password"), AllowAnonymous, EnableRateLimiting(RateLimits.PasswordReset)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await auth.ResetPassword(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("change-password"), Authorize, EnableRateLimiting(RateLimits.Auth)]
    public Task<AuthResponse> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
        => auth.ChangePassword(User.GetUserId(), request, ClientIp, cancellationToken);

    [HttpGet("me"), Authorize]
    public async Task<ActionResult<AuthUser>> Me(CancellationToken cancellationToken)
    {
        var user = await auth.GetCurrentUser(User.GetUserId(), cancellationToken);
        return user == null ? Unauthorized() : user;
    }
}
