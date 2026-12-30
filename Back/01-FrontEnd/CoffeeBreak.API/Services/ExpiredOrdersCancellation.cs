using CoffeeBreak.Application.Orders;

namespace CoffeeBreak.API.Services;

/// <summary>Cancela os pedidos sem aprovação CECO a menos de 24 horas do evento: ao subir e a cada 15 minutos.</summary>
public class ExpiredOrdersCancellation(IServiceScopeFactory scopes, ILogger<ExpiredOrdersCancellation> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<OrderService>().CancelExpired(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Falha ao cancelar os pedidos vencidos");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
