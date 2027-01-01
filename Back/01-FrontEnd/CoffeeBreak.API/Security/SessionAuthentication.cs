using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Text.Encodings.Web;
using CoffeeBreak.Domain.Interfaces.Services.Security;
using CoffeeBreak.Domain.Model.DTO.Security.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace CoffeeBreak.API.Security;

public static class Policies
{
    /// <summary>Usuário com senha temporária só acessa os endpoints de conta.</summary>
    public const string PasswordChanged = "PasswordChanged";
}

public static class RateLimits
{
    public const string Auth = "auth";
    public const string PasswordReset = "password-reset";
    public const string Csrf = "csrf";

    /// <summary>A chave do limite por cliente. Em IPv6 vale o prefixo /64, que é o que um único assinante costuma receber.</summary>
    public static string ClientKey(IPAddress? address)
    {
        if (address == null)
            return "unknown";
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();
        if (address.AddressFamily != AddressFamily.InterNetworkV6)
            return address.ToString();

        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return $"{new IPAddress(bytes)}/64";
    }
}

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
        => Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
}

public static class SessionCookie
{
    /// <summary>O prefixo __Host- obriga o navegador a exigir Secure, Path=/ e nenhum Domain.</summary>
    public const string Name = "__Host-session";

    private static CookieOptions Options() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Lax,
        Path = "/",
        IsEssential = true
    };

    public static void Write(HttpResponse response, string token) => response.Cookies.Append(Name, token, Options());

    public static void Delete(HttpResponse response) => response.Cookies.Delete(Name, Options());

    /// <summary>A sessão válida da requisição, anônima ou não.</summary>
    public static SessionInfo? GetSession(this HttpContext context) => context.Features.Get<SessionInfo>();
}

/// <summary>Autentica pelo cookie de sessão. A sessão é conferida no banco a cada requisição.</summary>
public class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
    IAuthService auth, IProblemDetailsService problemDetails)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Session";
    private const string MustChangePasswordClaim = "must_change_password";

    public static bool IsMustChangePassword(Claim claim) => claim.Type == MustChangePasswordClaim;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var token = Request.Cookies[SessionCookie.Name];
        if (string.IsNullOrEmpty(token))
            return AuthenticateResult.NoResult();

        var session = await auth.GetSession(token, Context.RequestAborted);
        if (session == null)
            return AuthenticateResult.Fail("Sessão inválida ou expirada.");

        Context.Features.Set(session);
        if (session.UserId == null)
            return AuthenticateResult.NoResult();

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, session.UserId.Value.ToString())], SchemeName);
        if (session.MustChangePassword)
            identity.AddClaim(new Claim(MustChangePasswordClaim, "true"));

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
        => await Problems.Write(problemDetails, Context, StatusCodes.Status401Unauthorized,
            "SESSION_EXPIRED", "Sessão expirada.");
}

public static class SessionAuthentication
{
    public static IServiceCollection AddSessionAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(SessionAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(SessionAuthenticationHandler.SchemeName, null);

        // Seguro por padrão: todo endpoint exige autenticação, exceto os [AllowAnonymous].
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Policies.PasswordChanged, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context => !context.User.HasClaim(SessionAuthenticationHandler.IsMustChangePassword)));

        return services;
    }
}
