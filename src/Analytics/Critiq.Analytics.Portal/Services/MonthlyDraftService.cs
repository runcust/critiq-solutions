using Microsoft.Extensions.Options;

namespace Critiq.Analytics.Portal.Services;

/// <summary>
/// Creates last month's report drafts on or after the 1st and emails the internal team.
/// Runs inside the web app, so on shared IIS hosting it only runs while the app pool is awake;
/// it catches up on the next check because draft creation is idempotent.
/// </summary>
public sealed class MonthlyDraftService(
    IServiceScopeFactory scopes,
    IOptions<PortalOptions> options,
    LocalClock clock,
    ILogger<MonthlyDraftService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var o = options.Value.MonthlyDrafts;
        if (!o.Enabled)
        {
            return;
        }

        // Let the app finish starting (and migrations run) before the first check.
        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(5, o.CheckIntervalMinutes)));
        do
        {
            try
            {
                if (clock.Now.Hour >= o.RunAfterLocalHour)
                {
                    await using var scope = scopes.CreateAsyncScope();
                    var workflow = scope.ServiceProvider.GetRequiredService<ReportWorkflowService>();
                    var created = await workflow.CreateMonthlyDraftsAsync(clock.Today, stoppingToken);
                    if (created > 0)
                    {
                        logger.LogInformation("Created {Count} monthly report draft(s)", created);
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Monthly draft check failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
