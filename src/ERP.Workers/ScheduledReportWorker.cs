using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Reports.Infrastructure.Persistence;
using ERP.Platform.Email;
using Microsoft.EntityFrameworkCore;

namespace ERP.Workers;

public class ScheduledReportWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ScheduledReportWorker> _logger;

    public ScheduledReportWorker(IServiceScopeFactory scopeFactory, ILogger<ScheduledReportWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(180), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await RunOnce(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "ScheduledReportWorker run failed; will retry in 1 h.");
            }
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }

    private async Task RunOnce(CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        List<(Guid ReportId, Guid TenantId, string Name, string ReportType, string Recipients)> worklist;
        using (var listScope = _scopeFactory.CreateScope())
        {
            var db = listScope.ServiceProvider.GetRequiredService<ReportsDbContext>();
            var all = await db.ScheduledReports.IgnoreQueryFilters()
                .Where(r => r.IsActive)
                .ToListAsync(ct);

            worklist = all
                .Where(r => IsDue(r, now))
                .Select(r => (r.Id, r.TenantId, r.Name, r.ReportType, r.Recipients))
                .ToList();
        }

        _logger.LogInformation("ScheduledReportWorker: {Count} report(s) due.", worklist.Count);

        foreach (var (reportId, tenantId, name, reportType, recipients) in worklist)
        {
            using var scope = _scopeFactory.CreateScope();
            var workerCtx = scope.ServiceProvider.GetRequiredService<WorkerTenantContext>();
            workerCtx.TenantId = tenantId;

            try
            {
                var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
                var html = BuildReportHtml(name, reportType, now);

                foreach (var email in recipients.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    await emailSender.SendAsync(email, $"Scheduled Report: {name}", html, ct,
                        context: $"reports.scheduled:{reportId}");
                }

                var db = scope.ServiceProvider.GetRequiredService<ReportsDbContext>();
                var report = await db.ScheduledReports.IgnoreQueryFilters()
                    .SingleOrDefaultAsync(r => r.Id == reportId, ct);
                if (report is not null)
                {
                    report.LastRunAt = now;
                    await db.SaveChangesAsync(ct);
                }

                _logger.LogInformation("ScheduledReportWorker: sent '{Name}' to {Recipients}.", name, recipients);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "ScheduledReportWorker: failed for report {ReportId}.", reportId);
            }
        }
    }

    private static bool IsDue(ScheduledReport r, DateTime now)
    {
        if (r.LastRunAt == null)
            return now.Hour == r.SendHourUtc;

        var last = r.LastRunAt.Value;
        return r.Frequency switch
        {
            "Daily" => last.Date < now.Date && now.Hour >= r.SendHourUtc,
            "Weekly" => r.DayOfWeek.HasValue && (int)now.DayOfWeek == r.DayOfWeek.Value
                        && last.Date < now.Date && now.Hour >= r.SendHourUtc,
            "Monthly" => r.DayOfMonth.HasValue && now.Day == r.DayOfMonth.Value
                         && (last.Month != now.Month || last.Year != now.Year) && now.Hour >= r.SendHourUtc,
            _ => false
        };
    }

    private static string BuildReportHtml(string name, string reportType, DateTime generatedAt) => $"""
        <html><body>
        <h2>{name}</h2>
        <p>Report type: <strong>{reportType}</strong></p>
        <p>Generated at: {generatedAt:f} UTC</p>
        <p>This is your scheduled report. Please log in to the ERP system for full details and interactive reports.</p>
        </body></html>
        """;
}
