using System.Text.Json;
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
            DeliveryChannel = request.DeliveryChannel,
            Parameters = request.Parameters,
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
        report.DeliveryChannel = request.DeliveryChannel;
        report.Parameters = request.Parameters;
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

    public async Task<IReadOnlyList<ScheduledReportRunDto>> GetRunHistory(Guid reportId, CancellationToken ct)
    {
        var rows = await _db.ScheduledReportRuns.AsNoTracking()
            .Where(r => r.ReportId == reportId)
            .OrderByDescending(r => r.RanAt)
            .Take(50)
            .ToListAsync(ct);
        return rows.Select(r => new ScheduledReportRunDto(r.Id, r.RanAt, r.Status, r.ErrorMessage, r.RecipientCount)).ToList();
    }

    public async Task LogRun(Guid tenantId, Guid reportId, DateTime ranAt, string status, string? errorMessage, int recipientCount, CancellationToken ct)
    {
        _db.ScheduledReportRuns.Add(new ScheduledReportRun
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ReportId = reportId,
            RanAt = ranAt,
            Status = status,
            ErrorMessage = errorMessage,
            RecipientCount = recipientCount,
        });
        await _db.SaveChangesAsync(ct);
    }

    public ReportPreviewDto Preview(string reportType, string? parameters)
    {
        var html = ReportHtmlBuilder.BuildPreview(reportType, parameters, DateTime.UtcNow);
        return new ReportPreviewDto(html, reportType, parameters);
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
        r.SendHourUtc, r.Recipients, r.DeliveryChannel, r.Parameters,
        r.IsActive, r.LastRunAt, r.CreatedAt);
}
