using Service.HolidayServices.Earnings;

namespace API.BackgroundTasks;

/**
 * Automatically runs monthly earnings
 */
public class EarningsBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<EarningsBackgroundService> logger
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
        
        // Keep running until the application is shutting down
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();

                var earningService = scope.ServiceProvider
                    .GetRequiredService<EarningService>();

                logger.LogInformation("Starting monthly earnings processing.");

                await earningService.ProcessMonthlyEarnings(stoppingToken);

                logger.LogInformation(
                    "Monthly earnings processing completed."
                );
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
                    "An error occurred while processing monthly earnings."
                );
            }

            try
            {
                // Wait one day before the next execution.
                await Task.Delay(
                    TimeSpan.FromDays(1),
                    stoppingToken
                );
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}