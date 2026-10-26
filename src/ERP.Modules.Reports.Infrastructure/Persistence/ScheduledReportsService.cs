using ERP.Modules.Reports.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Reports.Infrastructure.Persistence;

public class ScheduledReportsService : IScheduledReportsService
{
    private readonly ReportsDbContext _db;

    public ScheduledReportsService(ReportsDbContext db) => _db = db;

    public async Task<IReadOnlyList<ScheduledReportDto>> GetAll(CancellationToken ct)
    {
        var rows = await _db.ScheduledReports.AsNoTracking()
            .OrderByDescending(r => r.CreatedAt).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<Guid> Create(Guid tenantId, CreateScheduledReportRequest request, CancellationToken ct)
    {
        var report = new ScheduledReport
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name,
            ReportType = request.ReportType,
            Frequency = request.Frequency,
            DayOfWeek = request.DayOfWeek,
            DayOfMonth = request.DayOfMonth,
            SendHourUtc = request.SendHourUtc,
            Recipients = request.Recipients,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
        _db.ScheduledReports.Add(report);
        await _db.SaveChangesAsync(ct);
        return report.Id;
    }

    public async Task Update(Guid id, UpdateScheduledReportRequest request, CancellationToken ct)
    {
        var report = await _db.ScheduledReports.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Scheduled report not found.");
        report.Name = request.Name;
        report.ReportType = request.ReportType;
        report.Frequency = request.Frequency;
        report.DayOfWeek = request.DayOfWeek;
        report.DayOfMonth = request.DayOfMonth;
        report.SendHourUtc = request.SendHourUtc;
        report.Recipients = request.Recipients;
        await _db.SaveChangesAsync(ct);
    }

    public async Task Toggle(Guid id, CancellationToken ct)
    {
        var report = await _db.ScheduledReports.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Scheduled report not found.");
        report.IsActive = !report.IsActive;
        await _db.SaveChangesAsync(ct);
    }

    public async Task Delete(Guid id, CancellationToken ct)
    {
        var report = await _db.ScheduledReports.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Scheduled report not found.");
        _db.ScheduledReports.Remove(report);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ScheduledReportDto>> GetDue(DateTime now, CancellationToken ct)
    {
        var all = await _db.ScheduledReports.IgnoreQueryFilters()
            .Where(r => r.IsActive)
            .ToListAsync(ct);

        return all.Where(r => IsDue(r, now)).Select(ToDto).ToList();
    }

    public async Task MarkRan(Guid id, DateTime ranAt, CancellationToken ct)
    {
        var report = await _db.ScheduledReports.IgnoreQueryFilters()
            .SingleOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new InvalidOperationException("Scheduled report not found.");
        report.LastRunAt = ranAt;
        await _db.SaveChangesAsync(ct);
    }

    private static bool IsDue(ScheduledReport r, DateTime now)
    {
        if (r.LastRunAt == null)
            return now.Hour == r.SendHourUtc;

        var last = r.LastRunAt.Value;
        return r.Frequency switch
        {
            "Daily" => last.Date < now.Date && now.Hour >= r.SendHourUtc,
            "Weekly" => r.DayOfWeek.HasValue &&
                        (int)now.DayOfWeek == r.DayOfWeek.Value &&
                        last.Date < now.Date &&
                        now.Hour >= r.SendHourUtc,
            "Monthly" => r.DayOfMonth.HasValue &&
                         now.Day == r.DayOfMonth.Value &&
                         (last.Month != now.Month || last.Year != now.Year) &&
                         now.Hour >= r.SendHourUtc,
            _ => false
        };
    }

    private static ScheduledReportDto ToDto(ScheduledReport r) => new(
        r.Id, r.Name, r.ReportType, r.Frequency, r.DayOfWeek, r.DayOfMonth,
        r.SendHourUtc, r.Recipients, r.IsActive, r.LastRunAt, r.CreatedAt);
}
