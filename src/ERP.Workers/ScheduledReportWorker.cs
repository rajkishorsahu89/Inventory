using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Reports.Infrastructure.Persistence;
using ERP.Platform.Email;
using ERP.Platform.Notifications;
using ERP.Platform.Users;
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

        List<(Guid ReportId, Guid TenantId, string Name, string ReportType, string Recipients, string DeliveryChannel, string? Parameters)> worklist;
        using (var listScope = _scopeFactory.CreateScope())
        {
            var db = listScope.ServiceProvider.GetRequiredService<ReportsDbContext>();
            var all = await db.ScheduledReports.IgnoreQueryFilters()
                .Where(r => r.IsActive)
                .ToListAsync(ct);

            worklist = all
                .Where(r => IsDue(r, now))
                .Select(r => (r.Id, r.TenantId, r.Name, r.ReportType, r.Recipients, r.DeliveryChannel, r.Parameters))
                .ToList();
        }

        _logger.LogInformation("ScheduledReportWorker: {Count} report(s) due.", worklist.Count);

        foreach (var (reportId, tenantId, name, reportType, recipients, deliveryChannel, parameters) in worklist)
        {
            using var scope = _scopeFactory.CreateScope();
            var workerCtx = scope.ServiceProvider.GetRequiredService<WorkerTenantContext>();
            workerCtx.TenantId = tenantId;

            var recipientList = recipients.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var recipientCount = 0;
            string? errorMessage = null;

            try
            {
                var html = ReportHtmlBuilder.BuildDelivery(name, reportType, parameters, now);

                // Email delivery
                if (deliveryChannel is "Email" or "Both")
                {
                    var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
                    foreach (var email in recipientList)
                    {
                        await emailSender.SendAsync(email, $"Scheduled Report: {name}", html, ct,
                            context: $"reports.scheduled:{reportId}");
                        recipientCount++;
                    }
                }

                // In-app delivery — match recipient emails to user accounts
                if (deliveryChannel is "InApp" or "Both")
                {
                    var userService = scope.ServiceProvider.GetRequiredService<IUserService>();
                    var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();
                    var typeLabel = ReportHtmlBuilder.GetLabel(reportType);

                    foreach (var email in recipientList)
                    {
                        try
                        {
                            var user = await userService.FindByEmail(email, ct);
                            if (user is null) continue;

                            await notifications.Create(
                                tenantId,
                                user.Id,
                                $"Scheduled Report: {name}",
                                $"Your {typeLabel} is ready. Generated {now:d MMM yyyy, HH:mm} UTC.",
                                "/reports/scheduled",
                                NotificationCategory.ScheduledReportDelivered,
                                ct);

                            if (deliveryChannel == "InApp") recipientCount++;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "ScheduledReportWorker: in-app notify failed for {Email}.", email);
                        }
                    }
                }

                var db = scope.ServiceProvider.GetRequiredService<ReportsDbContext>();
                var report = await db.ScheduledReports.IgnoreQueryFilters()
                    .SingleOrDefaultAsync(r => r.Id == reportId, ct);
                if (report is not null)
                {
                    report.LastRunAt = now;
                    db.ScheduledReportRuns.Add(new ScheduledReportRun
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        ReportId = reportId,
                        RanAt = now,
                        Status = "Success",
                        RecipientCount = recipientCount,
                    });
                    await db.SaveChangesAsync(ct);
                }

                _logger.LogInformation("ScheduledReportWorker: sent '{Name}' ({Channel}) to {Count} recipient(s).", name, deliveryChannel, recipientCount);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                errorMessage = ex.Message;
                _logger.LogError(ex, "ScheduledReportWorker: failed for report {ReportId}.", reportId);

                try
                {
                    var db = scope.ServiceProvider.GetRequiredService<ReportsDbContext>();
                    db.ScheduledReportRuns.Add(new ScheduledReportRun
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        ReportId = reportId,
                        RanAt = now,
                        Status = "Failed",
                        ErrorMessage = errorMessage,
                        RecipientCount = 0,
                    });
                    await db.SaveChangesAsync(ct);
                }
                catch { /* don't mask the original error */ }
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
}
