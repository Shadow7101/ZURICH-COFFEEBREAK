using System.Security.Claims;
using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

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
}

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
        => Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
}

public static class Authentication
{
    private const string MustChangePasswordClaim = "must_change_password";

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwt) =>
            {
                options.MapInboundClaims = false; // mantém "sub"
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Value.Issuer,
                    ValidAudience = jwt.Value.Audience,
                    IssuerSigningKey = JwtTokenService.CreateSigningKey(jwt.Value.Key),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
                options.Events = new JwtBearerEvents { OnTokenValidated = ValidateSession };
            });

        // Seguro por padrão: todo endpoint exige autenticação, exceto os [AllowAnonymous].
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Policies.PasswordChanged, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context => !context.User.HasClaim(c => c.Type == MustChangePasswordClaim)));

        return services;
    }

    /// <summary>Revogação imediata: rejeita o token de usuário excluído, inativo ou que trocou de senha.</summary>
    private static async Task ValidateSession(TokenValidatedContext context)
    {
        var principal = context.Principal!;
        if (!Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId)
            || !Guid.TryParse(principal.FindFirstValue(JwtTokenService.SecurityStampClaim), out var stamp))
        {
            context.Fail("Token inválido.");
            return;
        }

        var repository = context.HttpContext.RequestServices.GetRequiredService<IAuthRepository>();
        var user = await repository.FindById(userId, context.HttpContext.RequestAborted);
        if (user == null || !user.IsActive || user.SecurityStamp != stamp)
        {
            context.Fail("Sessão revogada.");
            return;
        }

        if (user.MustChangePassword)
            ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim(MustChangePasswordClaim, "true"));
    }
}
