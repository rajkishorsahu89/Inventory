using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Contracts.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Workers;

public class ContractRenewalAlertWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ContractRenewalAlertWorker> _logger;

    public ContractRenewalAlertWorker(IServiceScopeFactory scopeFactory, ILogger<ContractRenewalAlertWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(120), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await RunOnce(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "ContractRenewalAlertWorker run failed; will retry in 24 h.");
            }
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    private async Task RunOnce(CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        List<(Guid ContractId, Guid TenantId, string ContractNumber, string Title, DateTime EndDate, int AlertDays)> worklist;
        using (var listScope = _scopeFactory.CreateScope())
        {
            var db = listScope.ServiceProvider.GetRequiredService<ContractsDbContext>();
            var rows = await db.Contracts.IgnoreQueryFilters()
                .Where(c => c.Status == "Active" && c.EndDate != null)
                .Select(c => new { c.Id, c.TenantId, c.ContractNumber, c.Title, c.EndDate, c.RenewalAlertDays })
                .ToListAsync(ct);

            worklist = rows
                .Where(c => c.EndDate!.Value <= now.AddDays(c.RenewalAlertDays))
                .Select(c => (c.Id, c.TenantId, c.ContractNumber, c.Title, c.EndDate!.Value, c.RenewalAlertDays))
                .ToList();
        }

        _logger.LogInformation("ContractRenewalAlertWorker: {Count} contract(s) due for renewal alert.", worklist.Count);

        foreach (var (contractId, tenantId, contractNumber, title, endDate, alertDays) in worklist)
        {
            _logger.LogInformation(
                "ContractRenewalAlertWorker: contract {ContractNumber} '{Title}' (tenant {TenantId}) expires {EndDate:d}, within {AlertDays}-day window.",
                contractNumber, title, tenantId, endDate, alertDays);
        }
    }
}
