using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Security;

public static class Problems
{
    /// <summary>ProblemDetails com o campo "code", para o frontend distinguir os casos.</summary>
    public static async Task Write(IProblemDetailsService service, HttpContext context, int status, string code, string detail)
    {
        context.Response.StatusCode = status;
        var problem = new ProblemDetails { Status = status, Detail = detail };
        problem.Extensions["code"] = code;
        await service.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
    }
}

/// <summary>
/// Proteção CSRF de todo endpoint que altera estado, sem exceções: origem, Fetch Metadata e
/// token sincronizado com a sessão. Roda depois da autenticação e antes da autorização.
/// </summary>
public class CsrfMiddleware(RequestDelegate next, IConfiguration configuration, ILogger<CsrfMiddleware> logger)
{
    public const string HeaderName = "X-CSRF-Token";
    public const string TokenPath = "/api/security/csrf";

    private const string OriginDenied = "Requisição não autorizada.";
    private const string TokenDenied = "Falha na validação de segurança.";

    private readonly HashSet<string> _allowedOrigins =
        new(configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [], StringComparer.OrdinalIgnoreCase);

    public async Task InvokeAsync(HttpContext context, IProblemDetailsService problemDetails)
    {
        var request = context.Request;
        var safe = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)
            || HttpMethods.IsOptions(request.Method) || HttpMethods.IsTrace(request.Method);

        Task Deny(int status, string code, string detail)
        {
            // Nunca registrar o token nem o cookie.
            logger.LogWarning("Requisição bloqueada ({Code}): {Method} {Path}, origem {Origin}, IP {Ip}, correlação {TraceId}",
                code, request.Method, request.Path, request.Headers.Origin.ToString(),
                context.Connection.RemoteIpAddress, context.TraceIdentifier);
            return Problems.Write(problemDetails, context, status, code, detail);
        }

        if (safe)
        {
            // A entrega do token também é restrita às origens autorizadas.
            if (request.Path.Equals(TokenPath, StringComparison.OrdinalIgnoreCase) && HttpMethods.IsGet(request.Method)
                && (request.Headers["Sec-Fetch-Site"] == "cross-site"
                    || (request.Headers.Origin.Count > 0 && !IsTrusted(request, request.Headers.Origin.ToString()))))
            {
                await Deny(StatusCodes.Status403Forbidden, "ORIGIN_NOT_ALLOWED", OriginDenied);
                return;
            }

            await next(context);
            return;
        }

        if (!IsOriginAllowed(request))
        {
            await Deny(StatusCodes.Status403Forbidden, "ORIGIN_NOT_ALLOWED", OriginDenied);
            return;
        }

        var session = context.GetSession();
        if (session == null)
        {
            await Deny(StatusCodes.Status401Unauthorized, "SESSION_EXPIRED", "Sessão expirada.");
            return;
        }

        var received = request.Headers[HeaderName].ToString();
        if (received.Length == 0)
        {
            await Deny(StatusCodes.Status403Forbidden, "CSRF_TOKEN_MISSING", TokenDenied);
            return;
        }

        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(received), Encoding.UTF8.GetBytes(session.CsrfToken)))
        {
            await Deny(StatusCodes.Status403Forbidden, "CSRF_TOKEN_INVALID", TokenDenied);
            return;
        }

        await next(context);
    }

    private bool IsOriginAllowed(HttpRequest request)
    {
        // Sem Origin, vale a origem do Referer. Sem os dois, a requisição é recusada.
        var origin = request.Headers.Origin.ToString();
        if (origin.Length == 0 && Uri.TryCreate(request.Headers.Referer.ToString(), UriKind.Absolute, out var referer))
            origin = referer.GetLeftPart(UriPartial.Authority);

        return request.Headers["Sec-Fetch-Site"].ToString() switch
        {
            // O navegador já garante a mesma origem, mas a origem informada ainda é conferida.
            "" or "same-origin" or "none" => IsTrusted(request, origin),
            // Mesmo site não é mesma origem: exige a origem na lista.
            "same-site" => _allowedOrigins.Contains(origin),
            _ => false
        };
    }

    private bool IsTrusted(HttpRequest request, string origin)
        => _allowedOrigins.Contains(origin)
            || string.Equals(origin, $"{request.Scheme}://{request.Host}", StringComparison.OrdinalIgnoreCase);
}
