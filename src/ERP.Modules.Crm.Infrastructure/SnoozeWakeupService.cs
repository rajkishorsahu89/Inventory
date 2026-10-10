using ERP.Modules.Crm.Application.Conversations;
using ERP.Modules.Crm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Crm.Infrastructure;

public class SnoozeWakeupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SnoozeWakeupService> _logger;

    public SnoozeWakeupService(IServiceScopeFactory scopeFactory, ILogger<SnoozeWakeupService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            try { await WakeExpiredSnoozesAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            { _logger.LogWarning(ex, "Snooze wakeup tick failed."); }
        }
    }

    private async Task WakeExpiredSnoozesAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
        var notifier = scope.ServiceProvider.GetRequiredService<IConversationNotifier>();

        var now = DateTime.UtcNow;
        var expired = await db.Conversations
            .IgnoreQueryFilters()
            .Where(c => c.SnoozeUntil != null && c.SnoozeUntil <= now)
            .ToListAsync(ct);

        foreach (var conv in expired)
        {
            conv.Unsnooze();
        }

        if (expired.Count == 0) return;

        await db.SaveChangesAsync(ct);

        // Notify each tenant group that their snoozed conversations woke up
        var byTenant = expired.GroupBy(c => c.TenantId);
        foreach (var grp in byTenant)
        {
            var summaries = await db.Conversations
                .IgnoreQueryFilters()
                .Where(c => grp.Select(x => x.Id).Contains(c.Id))
                .ToListAsync(ct);

            foreach (var conv in summaries)
            {
                var dto = new ConversationDto(
                    conv.Id, conv.Channel.ToString(), conv.Status.ToString(),
                    conv.ExternalId, conv.ContactName, conv.LeadId, conv.ContactId,
                    conv.CreatedAt, conv.LastMessageAt, conv.UnreadCount,
                    string.Empty,
                    conv.AssignedAgentId, conv.AssignedAgentName);

                await notifier.NotifyConversationUpdatedAsync(grp.Key, dto, ct);
            }
        }
    }
}
