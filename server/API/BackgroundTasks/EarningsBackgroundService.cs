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
        // Keep running until the application is shutting down
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var delay = UntilNextRun();
                logger.LogInformation(
                    "Next earnings run in {Delay}.",
                    delay);

                await Task.Delay(delay, stoppingToken);
                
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
    
    private static TimeSpan UntilNextRun()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows()
                ? "W. Europe Standard Time"
                : "Europe/Copenhagen");

        var now = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone);
        var nextRun = now.Date.AddHours(3);

        if (now.DateTime >= nextRun)
            nextRun = nextRun.AddDays(1);

        var nextRunLocal = DateTime.SpecifyKind(nextRun, DateTimeKind.Unspecified);
        var nextRunUtc = TimeZoneInfo.ConvertTimeToUtc(nextRunLocal, timeZone);

        return nextRunUtc - DateTime.UtcNow;
    }
}