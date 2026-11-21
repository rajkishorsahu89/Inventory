using ERP.Modules.HR.Application;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Workers;

// Runs daily. Finds every employee whose LastWorkingDay equals today and whose
// status is still OnNoticePeriod, then marks them Terminated. This is automatic —
// HR can still open an offboarding workflow separately for asset returns, etc.
public class NoticeExpiryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NoticeExpiryWorker> _logger;

    public NoticeExpiryWorker(IServiceScopeFactory scopeFactory, ILogger<NoticeExpiryWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Stagger startup so the API has time to migrate before this first fires.
        await Task.Delay(TimeSpan.FromMinutes(3), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await RunOnce(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "NoticeExpiryWorker run failed; will retry in 24 h.");
            }
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    private async Task RunOnce(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // Phase 1 — build cross-tenant worklist (bypass query filter).
        List<(Guid EmployeeId, Guid TenantId)> due;
        using (var listScope = _scopeFactory.CreateScope())
        {
            var db = listScope.ServiceProvider.GetRequiredService<HrDbContext>();
            due = await db.Employees
                .IgnoreQueryFilters()
                .Where(e => e.LastWorkingDay == today && e.Status == EmployeeStatus.OnNoticePeriod)
                .Select(e => new { e.Id, e.TenantId })
                .ToListAsync(ct)
                .ContinueWith(t => t.Result.Select(x => (x.Id, x.TenantId)).ToList(), ct);
        }

        if (due.Count == 0)
            return;

        var terminated = 0;
        foreach (var (employeeId, tenantId) in due)
        {
            ct.ThrowIfCancellationRequested();

            using var scope = _scopeFactory.CreateScope();
            var workerCtx = scope.ServiceProvider.GetRequiredService<WorkerTenantContext>();
            workerCtx.TenantId = tenantId;

            try
            {
                var repo = scope.ServiceProvider.GetRequiredService<IEmployeeRepository>();
                var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

                var employee = await repo.GetById(employeeId, ct);
                if (employee is null || employee.Status != EmployeeStatus.OnNoticePeriod)
                    continue;

                employee.MarkTerminated();
                await uow.SaveChangesAsync(ct);
                terminated++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "NoticeExpiryWorker: failed to mark employee {EmployeeId} (tenant {TenantId}) as terminated.", employeeId, tenantId);
            }
        }

        _logger.LogInformation("NoticeExpiryWorker: {Terminated}/{Total} employee(s) marked Terminated on LWD {Today}.", terminated, due.Count, today);
    }
}
