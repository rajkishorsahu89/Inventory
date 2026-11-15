using ERP.Modules.Crm.Domain.Conversations;
using ERP.Modules.Crm.Infrastructure.Automation;
using ERP.Modules.Crm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Crm.Infrastructure;

public class AutomationStepProcessorService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AutomationStepProcessorService> _logger;

    public AutomationStepProcessorService(IServiceScopeFactory scopeFactory, ILogger<AutomationStepProcessorService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            try { await ProcessDueStepsAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            { _logger.LogWarning(ex, "Automation step processor tick failed."); }
        }
    }

    private async Task ProcessDueStepsAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
        var executor = scope.ServiceProvider.GetRequiredService<AutomationExecutor>();

        var now = DateTime.UtcNow;
        var due = await db.PendingAutomationSteps
            .IgnoreQueryFilters()
            .Where(p => !p.Cancelled && p.ProcessedAt == null && p.DueAt <= now)
            .OrderBy(p => p.TenantId).ThenBy(p => p.ConversationId).ThenBy(p => p.StepOrder)
            .ToListAsync(ct);

        foreach (var step in due)
        {
            if (!Enum.TryParse<Channel>(step.Channel, out var channel)) continue;

            await executor.ExecuteSingleStepAsync(
                step.TenantId, step.ExternalId, channel, step.ConversationId,
                step.ActionType, step.TemplateId, step.MessageBody,
                step.AgentId, step.AgentName, step.LabelId, step.LabelName,
                step.StageId, step.TaskTitle, null, null, ct);

            step.MarkProcessed();
        }

        if (due.Count > 0)
            await db.SaveChangesAsync(ct);
    }
}
