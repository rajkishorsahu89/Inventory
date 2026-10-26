using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Maintenance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Workers;

public class MaintenanceDueAlertWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MaintenanceDueAlertWorker> _logger;

    public MaintenanceDueAlertWorker(IServiceScopeFactory scopeFactory, ILogger<MaintenanceDueAlertWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(150), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await RunOnce(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "MaintenanceDueAlertWorker run failed; will retry in 24 h.");
            }
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    private async Task RunOnce(CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        List<(Guid ScheduleId, Guid TenantId, string Title)> worklist;
        using (var listScope = _scopeFactory.CreateScope())
        {
            var db = listScope.ServiceProvider.GetRequiredService<MaintenanceDbContext>();

            var dueSchedules = await db.Schedules.IgnoreQueryFilters()
                .Where(s => s.IsActive && s.NextDueDate <= now)
                .Select(s => new { s.Id, s.TenantId, s.Title })
                .ToListAsync(ct);

            var dueIds = dueSchedules.Select(s => s.Id).ToList();

            var existingOpenWoScheduleIds = await db.WorkOrders.IgnoreQueryFilters()
                .Where(w => dueIds.Contains(w.ScheduleId!.Value) &&
                            (w.Status == "Open" || w.Status == "InProgress"))
                .Select(w => w.ScheduleId!.Value)
                .Distinct()
                .ToListAsync(ct);

            worklist = dueSchedules
                .Where(s => !existingOpenWoScheduleIds.Contains(s.Id))
                .Select(s => (s.Id, s.TenantId, s.Title))
                .ToList();
        }

        _logger.LogInformation("MaintenanceDueAlertWorker: {Count} schedule(s) need work orders.", worklist.Count);

        foreach (var (scheduleId, tenantId, title) in worklist)
        {
            using var scope = _scopeFactory.CreateScope();
            var workerCtx = scope.ServiceProvider.GetRequiredService<WorkerTenantContext>();
            workerCtx.TenantId = tenantId;

            var db = scope.ServiceProvider.GetRequiredService<MaintenanceDbContext>();
            try
            {
                var schedule = await db.Schedules.IgnoreQueryFilters()
                    .SingleOrDefaultAsync(s => s.Id == scheduleId, ct);
                if (schedule is null) continue;

                var seq = await db.WorkOrders.IgnoreQueryFilters().CountAsync(ct) + 1;
                var wo = new MaintenanceWorkOrder
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    WorkOrderNumber = $"WO-{seq:D4}",
                    ScheduleId = scheduleId,
                    Title = $"Scheduled: {title}",
                    Status = "Open",
                    Priority = "Normal",
                    DueDate = schedule.NextDueDate,
                    CreatedAt = DateTime.UtcNow,
                };
                db.WorkOrders.Add(wo);
                await db.SaveChangesAsync(ct);

                _logger.LogInformation(
                    "MaintenanceDueAlertWorker: created work order {WoNumber} for schedule '{Title}' (tenant {TenantId}).",
                    wo.WorkOrderNumber, title, tenantId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "MaintenanceDueAlertWorker: failed for schedule {ScheduleId}.", scheduleId);
            }
        }
    }
}
