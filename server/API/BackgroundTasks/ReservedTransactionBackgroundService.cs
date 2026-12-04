using Service.HolidayServices;

namespace API.BackgroundTasks;

/// <summary>
/// Automatically converts reserved holiday transactions
/// into used transactions when the holiday starts.
/// </summary>
public class ReservedTransactionBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<ReservedTransactionBackgroundService> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
        
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();

                var reservedTransactionService = scope.ServiceProvider
                    .GetRequiredService<ReservedTransactionService>();

                logger.LogInformation(
                    "Starting reserved transaction processing.");

                var today = DateOnly.FromDateTime(DateTime.UtcNow);

                await reservedTransactionService
                    .ConvertStartedReservationsAsync(today);

                logger.LogInformation(
                    "Reserved transaction processing completed.");
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "An error occurred while processing reserved transactions.");
            }

            try
            {
                // Wait one day before the next execution.
                await Task.Delay(
                    TimeSpan.FromDays(1),
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}