using Hrm.Application.Attendance;

namespace Hrm.Api.Services;

public sealed class AttendanceDailyReviewWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<AttendanceDailyReviewWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await SynchronizeOnceAsync(stoppingToken);
        using var timer = new PeriodicTimer(Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await SynchronizeOnceAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal host shutdown.
        }
    }

    private async Task SynchronizeOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var changed = await scope.ServiceProvider
                .GetRequiredService<AttendanceDailyReviewSynchronizer>()
                .SynchronizeAsync(DateTimeOffset.UtcNow, cancellationToken);
            if (changed > 0)
                logger.LogInformation("Attendance daily review synchronized {ChangedCount} transitions.", changed);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Attendance daily review synchronization failed.");
        }
    }
}
