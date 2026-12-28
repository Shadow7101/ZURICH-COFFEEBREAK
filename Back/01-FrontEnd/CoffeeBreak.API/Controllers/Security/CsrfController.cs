using CoffeeBreak.API.Security;
using CoffeeBreak.Domain.Interfaces.Services.Security;
using CoffeeBreak.Domain.Model.DTO.Security.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CoffeeBreak.API.Controllers.Security;

[ApiController]
[Route("api/security/csrf")]
[Produces("application/json")]
public class CsrfController(IAuthService auth) : ControllerBase
{
    /// <summary>Token CSRF da sessão atual. Sem sessão, cria uma anônima e grava o cookie.</summary>
    [HttpGet, AllowAnonymous, EnableRateLimiting(RateLimits.Csrf)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<CsrfResponse> Get(CancellationToken cancellationToken)
    {
        var token = HttpContext.GetSession()?.CsrfToken;
        if (token == null)
        {
            var session = await auth.StartAnonymousSession(HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
            SessionCookie.Write(Response, session.Token);
            token = session.CsrfToken;
        }

        return new CsrfResponse { CsrfToken = token };
    }
}
