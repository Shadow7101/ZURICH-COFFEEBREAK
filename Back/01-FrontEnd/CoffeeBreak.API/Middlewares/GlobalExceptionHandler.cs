using CoffeeBreak.Domain.Model.More;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.API.Middlewares;

/// <summary>Converte exceções em ProblemDetails, sem expor detalhes internos.</summary>
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Não autorizado", exception.Message),
            ForbiddenException or UnauthorizedAccessException => (StatusCodes.Status403Forbidden, "Acesso negado", exception.Message),
            NotFoundException => (StatusCodes.Status404NotFound, "Registro não encontrado", exception.Message),
            BusinessException => (StatusCodes.Status400BadRequest, "Regra de negócio violada", exception.Message),
            ConcurrencyException => (StatusCodes.Status409Conflict, "Registro alterado", exception.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Registro alterado", ConcurrencyException.Text),
            DbUpdateException => (StatusCodes.Status409Conflict, "Conflito de dados", "Registro duplicado, referência inexistente ou em uso."),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno no servidor", null)
        };

        if (status >= 500 || exception is DbUpdateException)
            logger.LogError(exception, "Erro ao processar a requisição");

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = detail }
        });
    }
}
