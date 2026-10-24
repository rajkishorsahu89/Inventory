using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Finance.Application;
using ERP.Modules.Finance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Workers;

// Runs once daily. For each tenant, finds active recurring journal templates
// whose NextRunDate is today or earlier, posts a journal entry from their lines,
// then advances NextRunDate via RecordPosted().
public class RecurringJournalWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RecurringJournalWorker> _logger;

    public RecurringJournalWorker(IServiceScopeFactory scopeFactory, ILogger<RecurringJournalWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await RunOnce(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "RecurringJournalWorker run failed; will retry in 24 h.");
            }
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    private async Task RunOnce(CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        // Phase 1 — cross-tenant worklist (bypass query filter).
        List<(Guid TemplateId, Guid TenantId)> worklist;
        using (var listScope = _scopeFactory.CreateScope())
        {
            var db = listScope.ServiceProvider.GetRequiredService<FinanceDbContext>();
            worklist = await db.RecurringJournalTemplates.IgnoreQueryFilters()
                .Where(t => t.IsActive && t.NextRunDate != null && t.NextRunDate <= now)
                .Select(t => new { t.Id, t.TenantId })
                .ToListAsync(ct)
                .ContinueWith(r => r.Result.Select(x => (x.Id, x.TenantId)).ToList(), ct);
        }

        _logger.LogInformation("RecurringJournalWorker: {Count} template(s) due.", worklist.Count);

        // Phase 2 — per-template scoped execution.
        foreach (var (templateId, tenantId) in worklist)
        {
            using var scope = _scopeFactory.CreateScope();
            var workerCtx = scope.ServiceProvider.GetRequiredService<WorkerTenantContext>();
            workerCtx.TenantId = tenantId;

            var db = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();
            var finance = scope.ServiceProvider.GetRequiredService<IFinanceService>();

            try
            {
                var template = await db.RecurringJournalTemplates
                    .Include(t => t.Lines)
                    .SingleOrDefaultAsync(t => t.Id == templateId, ct);

                if (template is null || !template.IsActive || template.NextRunDate > now)
                    continue;

                // Map template lines to AutoJournalLines.
                var autoLines = template.Lines
                    .Select(l => new AutoJournalLine(
                        l.AccountCode,  // We carry the account code; auto-journal resolves by type.
                        l.Debit,
                        l.Credit))
                    .ToList();

                // Post directly as a journal entry to keep full fidelity (debit/credit per account).
                var entryRequest = new CreateJournalEntryRequest(
                    EntryDate: now,
                    Description: $"Recurring: {template.Name}",
                    Reference: $"REC-{now:yyyyMMdd}",
                    Lines: template.Lines.Select(l => new CreateJournalEntryLineRequest(
                        l.AccountId, l.AccountCode, l.AccountName, l.Description, l.Debit, l.Credit)).ToList());

                var entryId = await finance.CreateJournalEntry(tenantId, entryRequest, ct);
                await finance.PostJournalEntry(entryId, ct);

                template.RecordPosted(now);
                await db.SaveChangesAsync(ct);

                _logger.LogInformation("RecurringJournalWorker: posted entry {EntryId} for template {TemplateId} (tenant {TenantId}).",
                    entryId, templateId, tenantId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "RecurringJournalWorker: failed for template {TemplateId} (tenant {TenantId}).",
                    templateId, tenantId);
            }
        }
    }
}
