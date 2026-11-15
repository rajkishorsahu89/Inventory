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
            await using var scope = _scopeFactory.CreateAsyncScope();
            var repo = scope.ServiceProvider.GetRequiredService<IBroadcastRepository>();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var due = await repo.GetDueScheduledAsync(ct);
            foreach (var campaign in due)
            {
                _logger.LogInformation("Firing scheduled broadcast {Id} ({Name}).", campaign.Id, campaign.Name);
                try
                {
                    await mediator.Send(new SendBroadcastCommand(campaign.Id), ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send scheduled broadcast {Id}.", campaign.Id);
                }
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogError(ex, "Error in ScheduledBroadcastWorker tick.");
        }
    }
}
