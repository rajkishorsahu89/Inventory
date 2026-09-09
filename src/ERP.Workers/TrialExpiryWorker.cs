using ERP.Platform.Subscriptions;

namespace ERP.Workers;

// §3.7: "Expiry — a background job, not a request-time check." Runs on a config-
// driven interval (default below) rather than a hardcoded "daily" — checking more
// often than necessary is harmless (idempotent, finds zero due trials most runs),
// checking less often than necessary delays a real expiry, so the safe default
// leans frequent. SubscriptionService is scoped (owns a DbContext); this worker is
// a singleton, so each tick creates its own DI scope rather than holding one open
// for the process lifetime.
public class TrialExpiryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TrialExpiryWorker> _logger;
    private readonly TimeSpan _interval;

    public TrialExpiryWorker(IServiceScopeFactory scopeFactory, ILogger<TrialExpiryWorker> logger, IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;

        var minutes = configuration.GetValue<int?>("TrialExpiryWorker:IntervalMinutes") ?? 60;
        _interval = TimeSpan.FromMinutes(minutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var subscriptionService = scope.ServiceProvider.GetRequiredService<SubscriptionService>();

                var expiredCount = await subscriptionService.ExpireDueTrials(stoppingToken);

                if (expiredCount > 0)
                    _logger.LogInformation("Expired {Count} trial subscription(s) past their TrialEndsAt.", expiredCount);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "TrialExpiryWorker run failed; will retry next interval.");
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }
}
