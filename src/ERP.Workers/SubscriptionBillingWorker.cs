using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Subscriptions.Application;
using ERP.Modules.Subscriptions.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Workers;

public class SubscriptionBillingWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SubscriptionBillingWorker> _logger;

    public SubscriptionBillingWorker(IServiceScopeFactory scopeFactory, ILogger<SubscriptionBillingWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(210), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await RunOnce(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "SubscriptionBillingWorker run failed; will retry in 24 h.");
            }
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    private async Task RunOnce(CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        List<(Guid SubId, Guid TenantId, string CustomerName, string BillingCycle, decimal Price)> worklist;
        using (var listScope = _scopeFactory.CreateScope())
        {
            var db = listScope.ServiceProvider.GetRequiredService<SubscriptionsDbContext>();
            var rows = await db.Subscriptions.IgnoreQueryFilters()
                .Where(s => (s.Status == "Active" || s.Status == "Trial") && s.CurrentPeriodEnd <= now)
                .Select(s => new { s.Id, s.TenantId, s.CustomerName, s.BillingCycle, s.Price })
                .ToListAsync(ct);
            worklist = rows.Select(s => (s.Id, s.TenantId, s.CustomerName, s.BillingCycle, s.Price)).ToList();
        }

        _logger.LogInformation("SubscriptionBillingWorker: {Count} subscription(s) due for billing.", worklist.Count);

        foreach (var (subId, tenantId, customerName, billingCycle, price) in worklist)
        {
            using var scope = _scopeFactory.CreateScope();
            var workerCtx = scope.ServiceProvider.GetRequiredService<WorkerTenantContext>();
            workerCtx.TenantId = tenantId;

            var db = scope.ServiceProvider.GetRequiredService<SubscriptionsDbContext>();
            try
            {
                var sub = await db.Subscriptions.IgnoreQueryFilters()
                    .SingleOrDefaultAsync(s => s.Id == subId, ct);
                if (sub is null) continue;

                var previousEnd = sub.CurrentPeriodEnd;
                sub.CurrentPeriodEnd = billingCycle switch
                {
                    "Monthly" => sub.CurrentPeriodEnd.AddMonths(1),
                    "Quarterly" => sub.CurrentPeriodEnd.AddMonths(3),
                    "Annual" => sub.CurrentPeriodEnd.AddYears(1),
                    _ => sub.CurrentPeriodEnd.AddMonths(1)
                };
                if (sub.Status == "Trial") sub.Status = "Active";

                // Create a pending payment record for this billing cycle
                var billingPeriod = previousEnd.ToString("yyyy-MM");
                var alreadyExists = await db.Payments.IgnoreQueryFilters()
                    .AnyAsync(p => p.SubscriptionId == subId && p.BillingPeriod == billingPeriod, ct);
                if (!alreadyExists)
                {
                    db.Payments.Add(new SubscriptionPayment
                    {
                        Id = Guid.NewGuid(), TenantId = tenantId, SubscriptionId = subId,
                        Amount = price, BillingPeriod = billingPeriod,
                        Status = "Pending", CreatedAt = DateTime.UtcNow,
                    });
                }

                // History entry
                db.History.Add(new SubscriptionHistoryEntry
                {
                    Id = Guid.NewGuid(), TenantId = tenantId, SubscriptionId = subId,
                    Event = "BillingPeriodAdvanced",
                    Description = $"Period advanced to {sub.CurrentPeriodEnd:MMM dd, yyyy}",
                    CreatedAt = DateTime.UtcNow,
                });

                await db.SaveChangesAsync(ct);

                _logger.LogInformation(
                    "SubscriptionBillingWorker: advanced billing period for '{CustomerName}' (sub {SubId}, tenant {TenantId}), next end: {NextEnd:d}.",
                    customerName, subId, tenantId, sub.CurrentPeriodEnd);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "SubscriptionBillingWorker: failed for subscription {SubId}.", subId);
            }
        }
    }
}
