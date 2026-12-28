using CoffeeBreak.Domain.Interfaces.Repositories.Security;

namespace CoffeeBreak.API.Services;

/// <summary>Apaga as sessões anônimas mortas: qualquer visitante cria uma, e elas não têm valor de auditoria.</summary>
public class SessionCleanup(IServiceScopeFactory scopes, ILogger<SessionCleanup> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IAuthRepository>()
                    .DeleteDeadAnonymousSessions(DateTime.UtcNow, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Falha ao limpar as sessões anônimas");
            }
        }
    }
}
