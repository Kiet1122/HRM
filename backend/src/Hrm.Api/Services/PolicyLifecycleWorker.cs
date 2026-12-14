using Hrm.Application.Policy;

namespace Hrm.Api.Services;

public sealed class PolicyLifecycleWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<PolicyLifecycleWorker> logger) : BackgroundService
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
            // Normal shutdown: the host cancels the worker token.
        }
    }

    private async Task SynchronizeOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            var now = DateTimeOffset.UtcNow;
            var localNow = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                now,
                GetVietnamTimeZoneId());
            using var scope = scopeFactory.CreateScope();
            var synchronizer = scope.ServiceProvider
                .GetRequiredService<PolicyLifecycleSynchronizer>();
            var changed = await synchronizer.SynchronizeAsync(
                DateOnly.FromDateTime(localNow.DateTime), now, cancellationToken);
            if (changed > 0)
                logger.LogInformation("Policy lifecycle synchronized: {ChangedCount} transitions.", changed);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Policy lifecycle synchronization failed.");
        }
    }

    private static string GetVietnamTimeZoneId()
    {
        try
        {
            TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            return "SE Asia Standard Time";
        }
        catch (TimeZoneNotFoundException)
        {
            return "Asia/Ho_Chi_Minh";
        }
    }
}
