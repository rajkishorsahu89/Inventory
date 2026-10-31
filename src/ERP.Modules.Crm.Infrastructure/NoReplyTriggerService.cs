using ERP.Modules.Crm.Domain.Conversations;
using ERP.Modules.Crm.Infrastructure.Automation;
using ERP.Modules.Crm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Crm.Infrastructure;

public class NoReplyTriggerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NoReplyTriggerService> _logger;

    public NoReplyTriggerService(IServiceScopeFactory scopeFactory, ILogger<NoReplyTriggerService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            try { await CheckNoReplyAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            { _logger.LogWarning(ex, "NoReply trigger check failed."); }
        }
    }

    private async Task CheckNoReplyAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
        var executor = scope.ServiceProvider.GetRequiredService<AutomationExecutor>();

        // Load all active NoReply flows grouped by channel
        var noReplyFlows = await db.AutomationFlows
            .IgnoreQueryFilters()
            .Where(f => f.Status == "Active" && f.TriggerType == "NoReply" && f.TriggerNoReplyHours != null)
            .Include(f => f.Steps)
            .ToListAsync(ct);

        if (noReplyFlows.Count == 0) return;

        var now = DateTime.UtcNow;

        foreach (var flow in noReplyFlows)
        {
            var cutoff = now.AddHours(-flow.TriggerNoReplyHours!.Value);

            // Find open conversations on this channel where:
            // - last inbound was before the cutoff (contact hasn't been replied to in X hours)
            // - last outbound is either null or older than last inbound (agent hasn't replied)
            // - this flow hasn't already been triggered for this conversation recently
            var candidates = await db.Conversations
                .IgnoreQueryFilters()
                .Where(c =>
                    c.TenantId == flow.TenantId &&
                    c.Channel.ToString() == flow.Channel &&
                    c.Status == ConversationStatus.Open &&
                    c.LastInboundAt != null &&
                    c.LastInboundAt <= cutoff &&
                    // Ensure agent hasn't replied after the last inbound message
                    (c.LastMessageAt == c.LastInboundAt))
                .ToListAsync(ct);

            if (candidates.Count == 0) continue;

            // Exclude conversations already triggered by this flow within the window
            var alreadyTriggeredIds = await db.AutomationFlowTriggerLogs
                .IgnoreQueryFilters()
                .Where(l =>
                    l.FlowId == flow.Id &&
                    l.TriggerType == "NoReply" &&
                    l.TriggeredAt >= cutoff &&
                    candidates.Select(c => c.Id).Contains(l.ConversationId))
                .Select(l => l.ConversationId)
                .ToHashSetAsync(ct);

            foreach (var conversation in candidates)
            {
                if (alreadyTriggeredIds.Contains(conversation.Id)) continue;

                try
                {
                    await executor.TriggerNoReplyFlowAsync(flow, conversation, ct);
                    _logger.LogInformation(
                        "NoReply flow {FlowId} triggered for conversation {ConvId}.", flow.Id, conversation.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "NoReply flow {FlowId} failed for conversation {ConvId}.", flow.Id, conversation.Id);
                }
            }
        }
    }
}
