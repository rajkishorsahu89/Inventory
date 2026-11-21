using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Leave;
using ERP.Modules.HR.Infrastructure.Persistence;
using ERP.Platform.Organisations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Workers;

// Runs daily. On January 1 (or any day a year-transition hasn't been processed yet),
// iterates every active tenant, computes carry-forward amounts for every active
// employee using the prior year's leave requests + the active leave policies, then
// inserts one LeaveCarryForwardRecord per (employee, leave-type) so the balance
// query uses a frozen amount rather than recalculating against potentially-changed
// policies throughout the new year.
public class LeaveCarryForwardWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<LeaveCarryForwardWorker> _logger;

    public LeaveCarryForwardWorker(IServiceScopeFactory scopeFactory, ILogger<LeaveCarryForwardWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await RunOnce(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "LeaveCarryForwardWorker run failed; will retry in 24 h.");
            }
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    private async Task RunOnce(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // Only meaningful in January — processing for the year that just started.
        if (today.Month != 1)
            return;

        var newYear = today.Year;
        var priorYear = newYear - 1;

        // Phase 1 — collect all tenants (bypass query filter).
        List<Guid> tenantIds;
        using (var listScope = _scopeFactory.CreateScope())
        {
            var db = listScope.ServiceProvider.GetRequiredService<HrDbContext>();
            tenantIds = await db.Employees
                .IgnoreQueryFilters()
                .Select(e => e.TenantId)
                .Distinct()
                .ToListAsync(ct);
        }

        foreach (var tenantId in tenantIds)
        {
            using var scope = _scopeFactory.CreateScope();
            var workerCtx = scope.ServiceProvider.GetRequiredService<WorkerTenantContext>();
            workerCtx.TenantId = tenantId;

            var db = scope.ServiceProvider.GetRequiredService<HrDbContext>();
            var carryForwardRepo = scope.ServiceProvider.GetRequiredService<ILeaveCarryForwardRecordRepository>();

            // Skip if already processed for this tenant + year.
            if (await carryForwardRepo.ExistsForYearAsync(tenantId, newYear, ct))
                continue;

            try
            {
                await ProcessTenant(tenantId, newYear, priorYear, db, carryForwardRepo, ct);
                await db.SaveChangesAsync(ct);
                _logger.LogInformation("LeaveCarryForwardWorker: processed carry-forward for tenant {TenantId}, year {Year}.", tenantId, newYear);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "LeaveCarryForwardWorker: failed for tenant {TenantId}.", tenantId);
            }
        }
    }

    private static async Task ProcessTenant(
        Guid tenantId, int newYear, int priorYear,
        HrDbContext db, ILeaveCarryForwardRecordRepository repo, CancellationToken ct)
    {
        var priorYearStart = new DateOnly(priorYear, 1, 1);
        var priorYearEnd = new DateOnly(priorYear, 12, 31);

        var policies = await db.LeavePolicies
            .Where(p => p.IsActive && p.CarryForwardLimit > 0)
            .ToListAsync(ct);

        if (policies.Count == 0)
            return;

        var employees = await db.Employees
            .Where(e => e.Status != EmployeeStatus.Offboarded && e.Status != EmployeeStatus.Terminated && e.DateOfJoining <= priorYearStart)
            .Select(e => e.Id)
            .ToListAsync(ct);

        if (employees.Count == 0)
            return;

        // Load all prior-year approved leave requests for this tenant in one query.
        var priorRequests = await db.LeaveRequests
            .Where(r => r.StartDate >= priorYearStart && r.StartDate <= priorYearEnd && r.Status == LeaveStatus.Approved)
            .Select(r => new { r.EmployeeId, r.LeaveType, r.StartDate, r.EndDate })
            .ToListAsync(ct);

        // Load holidays once; we do not need daily accuracy for carry-forward — business-
        // days calculation is a good-faith approximation. Use a simple working-day count.
        var holidays = await db.Holidays
            .Where(h => h.Date >= priorYearStart && h.Date <= priorYearEnd)
            .Select(h => h.Date)
            .ToListAsync(ct);
        var holidaySet = new HashSet<DateOnly>(holidays);

        foreach (var employeeId in employees)
        {
            foreach (var policy in policies)
            {
                var used = priorRequests
                    .Where(r => r.EmployeeId == employeeId && r.LeaveType == policy.Code)
                    .Sum(r => CountWorkingDays(r.StartDate, r.EndDate, holidaySet));

                var unused = Math.Max(0, policy.AnnualDays - used);
                var carryForward = Math.Min(policy.CarryForwardLimit, unused);

                if (carryForward > 0)
                    repo.Add(LeaveCarryForwardRecord.Create(tenantId, employeeId, newYear, policy.Code, carryForward));
            }
        }
    }

    private static int CountWorkingDays(DateOnly start, DateOnly end, HashSet<DateOnly> holidays)
    {
        var days = 0;
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            if (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;
            if (holidays.Contains(d))
                continue;
            days++;
        }
        return days;
    }
}
