using ERP.Modules.HR.Application.Activity;
using ERP.Modules.HR.Domain.Employees;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class ActivityService : IActivityService
{
    private readonly HrDbContext _db;

    public ActivityService(HrDbContext db) => _db = db;

    public async Task RecordHeartbeatAsync(Guid tenantId, Guid employeeId, bool isActive, string? pageRoute, string? appName, string? windowTitle, CancellationToken ct)
    {
        // Store raw heartbeat (pruned after 30 days by a future worker)
        _db.ActivityHeartbeats.Add(ActivityHeartbeat.Create(employeeId, tenantId, isActive, pageRoute, appName, windowTitle));

        // Upsert today's summary
        var today = DateTime.UtcNow.Date;
        var summary = await _db.EmployeeActivitySummaries
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId && s.Date == today, ct);

        if (summary is null)
        {
            summary = EmployeeActivitySummary.Create(employeeId, tenantId, today);
            _db.EmployeeActivitySummaries.Add(summary);
        }

        summary.AddHeartbeat(isActive);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<EmployeeActivityDto>> GetLiveDashboardAsync(Guid tenantId, CancellationToken ct)
    {
        var today = DateTime.UtcNow.Date;
        var onlineThreshold = DateTime.UtcNow.AddMinutes(-2);   // seen in last 2 min = online
        var activeThreshold = DateTime.UtcNow.AddMinutes(-6);   // seen in last 6 min = active (not idle)

        // Get all employees with their latest heartbeat and today's summary
        var employees = await _db.Employees
            .Where(e => e.Status == EmployeeStatus.Active)
            .Select(e => new
            {
                e.Id,
                e.FirstName,
                e.LastName,
                e.PhotoKey,
                e.DepartmentId,
                e.DesignationId,
            })
            .AsNoTracking()
            .ToListAsync(ct);

        var employeeIds = employees.Select(e => e.Id).ToList();

        var latestHeartbeats = await _db.ActivityHeartbeats
            .Where(h => employeeIds.Contains(h.EmployeeId))
            .GroupBy(h => h.EmployeeId)
            .Select(g => new
            {
                EmployeeId = g.Key,
                LastSeen = g.Max(h => h.Timestamp),
                LastIsActive = g.OrderByDescending(h => h.Timestamp).Select(h => h.IsActive).First(),
                LastPage = g.OrderByDescending(h => h.Timestamp).Select(h => h.PageRoute).First(),
                LastAppName = g.OrderByDescending(h => h.Timestamp).Select(h => h.AppName).First(),
                LastWindowTitle = g.OrderByDescending(h => h.Timestamp).Select(h => h.WindowTitle).First(),
            })
            .AsNoTracking()
            .ToListAsync(ct);

        var summaries = await _db.EmployeeActivitySummaries
            .Where(s => employeeIds.Contains(s.EmployeeId) && s.Date == today)
            .AsNoTracking()
            .ToListAsync(ct);

        var departments = await _db.Departments.AsNoTracking().ToDictionaryAsync(d => d.Id, d => d.Name, ct);
        var designations = await _db.Designations.AsNoTracking().ToDictionaryAsync(d => d.Id, d => d.Name, ct);

        var heartbeatMap = latestHeartbeats.ToDictionary(h => h.EmployeeId);
        var summaryMap = summaries.ToDictionary(s => s.EmployeeId);

        return employees.Select(e =>
        {
            heartbeatMap.TryGetValue(e.Id, out var hb);
            summaryMap.TryGetValue(e.Id, out var sm);

            var isOnline = hb is not null && hb.LastSeen >= onlineThreshold;
            var isActive = isOnline && hb!.LastIsActive && hb.LastSeen >= activeThreshold;

            string? deptName = null;
            if (e.DepartmentId.HasValue) departments.TryGetValue(e.DepartmentId.Value, out deptName);
            string? desigName = null;
            if (e.DesignationId.HasValue) designations.TryGetValue(e.DesignationId.Value, out desigName);

            return new EmployeeActivityDto(
                EmployeeId: e.Id,
                EmployeeName: $"{e.FirstName} {e.LastName}",
                PhotoUrl: e.PhotoKey,
                Department: deptName,
                Designation: desigName,
                IsOnline: isOnline,
                IsActive: isActive,
                CurrentPage: hb?.LastPage,
                AppName: hb?.LastAppName,
                WindowTitle: hb?.LastWindowTitle,
                LastSeenAt: hb?.LastSeen,
                ActiveSecondsToday: sm?.ActiveSeconds ?? 0,
                IdleSecondsToday: sm?.IdleSeconds ?? 0
            );
        }).ToList();
    }

    public async Task<IReadOnlyList<ActivitySummaryDto>> GetMyActivityAsync(Guid tenantId, Guid employeeId, CancellationToken ct)
    {
        var cutoff = DateTime.UtcNow.Date.AddDays(-30);
        var rows = await _db.EmployeeActivitySummaries
            .Where(s => s.EmployeeId == employeeId && s.Date >= cutoff)
            .OrderByDescending(s => s.Date)
            .AsNoTracking()
            .ToListAsync(ct);

        var emp = await _db.Employees
            .Where(e => e.Id == employeeId)
            .Select(e => new { e.FirstName, e.LastName })
            .FirstOrDefaultAsync(ct);

        var name = emp is null ? "" : $"{emp.FirstName} {emp.LastName}";

        return rows.Select(s => new ActivitySummaryDto(
            EmployeeId: s.EmployeeId,
            EmployeeName: name,
            Date: s.Date,
            ActiveSeconds: s.ActiveSeconds,
            IdleSeconds: s.IdleSeconds,
            LastSeenAt: s.LastSeenAt
        )).ToList();
    }

    public async Task<IReadOnlyList<AppActivityDto>> GetMyAppActivitiesAsync(Guid tenantId, Guid employeeId, CancellationToken ct)
    {
        var today = DateTime.UtcNow.Date;
        var raw = await _db.ActivityHeartbeats
            .Where(h => h.EmployeeId == employeeId && h.AppName != null && h.Timestamp >= today && h.IsActive)
            .GroupBy(h => h.AppName!)
            .Select(g => new { AppName = g.Key, Count = g.Count() })
            .AsNoTracking()
            .ToListAsync(ct);
        return raw.Select(g => new AppActivityDto(g.AppName, g.Count * 60))
                  .OrderByDescending(a => a.ActiveSeconds)
                  .ToList();
    }

    public async Task<Guid?> ResolveEmployeeByUserIdAsync(Guid tenantId, Guid userId, CancellationToken ct)
        => await _db.Employees
            .Where(e => e.UserId == userId)
            .Select(e => (Guid?)e.Id)
            .FirstOrDefaultAsync(ct);

    public async Task<EmployeeDetailDto?> GetEmployeeDetailAsync(Guid tenantId, Guid employeeId, CancellationToken ct)
    {
        var emp = await _db.Employees
            .Where(e => e.Id == employeeId)
            .Select(e => new { e.Id, e.FirstName, e.LastName, e.PhotoKey, e.DepartmentId, e.DesignationId })
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
        if (emp is null) return null;

        var today = DateTime.UtcNow.Date;
        var onlineThreshold = DateTime.UtcNow.AddMinutes(-2);
        var activeThreshold = DateTime.UtcNow.AddMinutes(-6);
        var cutoff = today.AddDays(-30);

        var latestHb = await _db.ActivityHeartbeats
            .Where(h => h.EmployeeId == employeeId)
            .OrderByDescending(h => h.Timestamp)
            .Select(h => new { h.Timestamp, h.IsActive, h.PageRoute, h.AppName, h.WindowTitle })
            .FirstOrDefaultAsync(ct);

        var todaySummary = await _db.EmployeeActivitySummaries
            .Where(s => s.EmployeeId == employeeId && s.Date == today)
            .FirstOrDefaultAsync(ct);

        var records = await _db.EmployeeActivitySummaries
            .Where(s => s.EmployeeId == employeeId && s.Date >= cutoff)
            .OrderByDescending(s => s.Date)
            .AsNoTracking()
            .ToListAsync(ct);

        var deptName = emp.DepartmentId.HasValue
            ? await _db.Departments.Where(d => d.Id == emp.DepartmentId).Select(d => d.Name).FirstOrDefaultAsync(ct)
            : null;
        var desigName = emp.DesignationId.HasValue
            ? await _db.Designations.Where(d => d.Id == emp.DesignationId).Select(d => d.Name).FirstOrDefaultAsync(ct)
            : null;

        var isOnline = latestHb is not null && latestHb.Timestamp >= onlineThreshold;
        var isActive = isOnline && latestHb!.IsActive && latestHb.Timestamp >= activeThreshold;
        var name = $"{emp.FirstName} {emp.LastName}";

        // Per-app active time today (each heartbeat = 60s)
        var appRaw = await _db.ActivityHeartbeats
            .Where(h => h.EmployeeId == employeeId && h.AppName != null && h.Timestamp >= today && h.IsActive)
            .GroupBy(h => h.AppName!)
            .Select(g => new { AppName = g.Key, Count = g.Count() })
            .AsNoTracking()
            .ToListAsync(ct);
        var appActivitiesToday = appRaw
            .Select(g => new AppActivityDto(g.AppName, g.Count * 60))
            .OrderByDescending(a => a.ActiveSeconds)
            .ToList();

        return new EmployeeDetailDto(
            EmployeeId: emp.Id,
            EmployeeName: name,
            Designation: desigName,
            Department: deptName,
            PhotoUrl: emp.PhotoKey,
            IsOnline: isOnline,
            IsActive: isActive,
            LastSeenAt: latestHb?.Timestamp,
            CurrentPage: latestHb?.PageRoute,
            AppName: latestHb?.AppName,
            WindowTitle: latestHb?.WindowTitle,
            ActiveSecondsToday: todaySummary?.ActiveSeconds ?? 0,
            IdleSecondsToday: todaySummary?.IdleSeconds ?? 0,
            Records: records.Select(s => new ActivitySummaryDto(s.EmployeeId, name, s.Date, s.ActiveSeconds, s.IdleSeconds, s.LastSeenAt)).ToList(),
            AppActivitiesToday: appActivitiesToday
        );
    }

    public async Task<DayDetailDto> GetMyDayDetailAsync(Guid tenantId, Guid employeeId, DateTime date, CancellationToken ct)
    {
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);

        var summary = await _db.EmployeeActivitySummaries
            .Where(s => s.EmployeeId == employeeId && s.Date == dayStart)
            .FirstOrDefaultAsync(ct);

        var appRaw = await _db.ActivityHeartbeats
            .Where(h => h.EmployeeId == employeeId && h.AppName != null
                     && h.Timestamp >= dayStart && h.Timestamp < dayEnd && h.IsActive)
            .GroupBy(h => h.AppName!)
            .Select(g => new { AppName = g.Key, Count = g.Count() })
            .AsNoTracking()
            .ToListAsync(ct);

        var apps = appRaw
            .Select(g => new AppActivityDto(g.AppName, g.Count * 60))
            .OrderByDescending(a => a.ActiveSeconds)
            .ToList();

        return new DayDetailDto(
            dayStart.ToString("yyyy-MM-dd"),
            summary?.ActiveSeconds ?? 0,
            summary?.IdleSeconds ?? 0,
            apps
        );
    }

    public async Task BulkSyncAwEventsAsync(Guid tenantId, Guid employeeId, AwEvent[] events, CancellationToken ct)
    {
        if (events.Length == 0) return;

        // Group by local date, sum active and idle seconds
        var byDay = events
            .GroupBy(e => e.Timestamp.UtcDateTime.Date)
            .Select(g => new
            {
                Date = g.Key,
                ActiveSeconds = (int)g.Where(e => e.Data.Status == "not-afk").Sum(e => e.Duration),
                IdleSeconds   = (int)g.Where(e => e.Data.Status == "afk").Sum(e => e.Duration),
            })
            .ToList();

        var dates = byDay.Select(d => d.Date).ToList();

        var existing = await _db.EmployeeActivitySummaries
            .Where(s => s.EmployeeId == employeeId && dates.Contains(s.Date))
            .ToListAsync(ct);

        var existingMap = existing.ToDictionary(s => s.Date);

        foreach (var day in byDay)
        {
            if (existingMap.TryGetValue(day.Date, out var summary))
            {
                summary.MergeAwSeconds(day.ActiveSeconds, day.IdleSeconds);
            }
            else
            {
                var newSummary = EmployeeActivitySummary.Create(employeeId, tenantId, day.Date);
                newSummary.MergeAwSeconds(day.ActiveSeconds, day.IdleSeconds);
                _db.EmployeeActivitySummaries.Add(newSummary);
            }
        }

        await _db.SaveChangesAsync(ct);
    }
}
