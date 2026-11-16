using ERP.Infrastructure.MultiTenancy;
using ERP.Modules.Crm.Application.Broadcast.SendBroadcast;
using ERP.Modules.Crm.Domain.Broadcast;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ERP.Api.Workers;

// Polls every 60 seconds for Draft broadcasts whose ScheduledAt has passed and
// dispatches SendBroadcastCommand for each one. Runs in the background without
// any external scheduler dependency.
public class ScheduledBroadcastWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ScheduledBroadcastWorker> _logger;

    public ScheduledBroadcastWorker(IServiceScopeFactory scopeFactory, ILogger<ScheduledBroadcastWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(60));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await FireDueBroadcastsAsync(stoppingToken);
        }
    }

    private async Task FireDueBroadcastsAsync(CancellationToken ct)
    {
        try
        {
            // Discovery scope: IgnoreQueryFilters is applied inside GetDueScheduledAsync
            // so no tenant context is needed here — it queries across all tenants.
            IReadOnlyList<IBroadcastCampaignRef> due;
            await using (var discoverScope = _scopeFactory.CreateAsyncScope())
            {
                var repo = discoverScope.ServiceProvider.GetRequiredService<IBroadcastRepository>();
                var campaigns = await repo.GetDueScheduledAsync(ct);
                due = campaigns.Select(c => new BroadcastRef(c.Id, c.TenantId)).ToList<IBroadcastCampaignRef>();
            }

            foreach (var campaign in due)
            {
                _logger.LogInformation("Firing scheduled broadcast {Id}.", campaign.BroadcastId);
                try
                {
                    // Each campaign gets its own scope with the tenant context seeded so the
                    // command handler's repository calls can resolve TenantId without HTTP context.
                    await using var sendScope = _scopeFactory.CreateAsyncScope();
                    var tenantCtx = sendScope.ServiceProvider.GetRequiredService<OverridableTenantContext>();
                    tenantCtx.SetTenantId(campaign.TenantId);
                    var mediator = sendScope.ServiceProvider.GetRequiredService<IMediator>();
                    await mediator.Send(new SendBroadcastCommand(campaign.BroadcastId), ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send scheduled broadcast {Id}.", campaign.BroadcastId);
                }
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogError(ex, "Error in ScheduledBroadcastWorker tick.");
        }
    }

    private interface IBroadcastCampaignRef { Guid BroadcastId { get; } Guid TenantId { get; } }
    private record BroadcastRef(Guid BroadcastId, Guid TenantId) : IBroadcastCampaignRef;
}
