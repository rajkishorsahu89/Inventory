using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Sales.Infrastructure.Persistence;
using ERP.Platform.Email;
using Microsoft.EntityFrameworkCore;

namespace ERP.Workers;

// Runs once daily. For each tenant, finds CustomerInvoices that are overdue
// (DueDate < today, Status is Unpaid/PartiallyPaid) and have a customer email
// address. Sends one payment-reminder email per invoice, then re-alerts every
// 7 days until the invoice is paid or the due date is removed.
public class OverdueInvoiceReminderWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OverdueInvoiceReminderWorker> _logger;

    public OverdueInvoiceReminderWorker(IServiceScopeFactory scopeFactory, ILogger<OverdueInvoiceReminderWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await RunOnce(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "OverdueInvoiceReminderWorker run failed; will retry in 24 h.");
            }
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    private async Task RunOnce(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var today = now.Date;
        var resendAfter = now.AddDays(-7);

        List<(Guid InvoiceId, Guid TenantId)> worklist;
        using (var listScope = _scopeFactory.CreateScope())
        {
            var db = listScope.ServiceProvider.GetRequiredService<SalesDbContext>();
            worklist = await db.CustomerInvoices
                .IgnoreQueryFilters()
                .Where(i =>
                    i.DueDate != null && i.DueDate < today &&
                    (i.Status == "Unpaid" || i.Status == "PartiallyPaid") &&
                    i.CustomerEmail != null &&
                    (i.LastOverdueReminderSentAt == null || i.LastOverdueReminderSentAt < resendAfter))
                .Select(i => new { i.Id, i.TenantId })
                .AsNoTracking()
                .ToListAsync(ct)
                .ContinueWith(t => t.Result.Select(x => (x.Id, x.TenantId)).ToList(), ct);
        }

        if (worklist.Count == 0) return;

        var sent = 0;
        foreach (var (invoiceId, tenantId) in worklist)
        {
            ct.ThrowIfCancellationRequested();
            using var scope = _scopeFactory.CreateScope();
            var tenantCtx = scope.ServiceProvider.GetRequiredService<WorkerTenantContext>();
            tenantCtx.TenantId = tenantId;
            try
            {
                if (await SendReminder(scope.ServiceProvider, invoiceId, now, ct))
                    sent++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "OverdueInvoiceReminderWorker failed for invoice {InvoiceId} (tenant {TenantId}).", invoiceId, tenantId);
            }
        }

        _logger.LogInformation("OverdueInvoiceReminderWorker: {Sent}/{Total} reminders sent.", sent, worklist.Count);
    }

    private async Task<bool> SendReminder(IServiceProvider services, Guid invoiceId, DateTime now, CancellationToken ct)
    {
        var db = services.GetRequiredService<SalesDbContext>();
        var invoice = await db.CustomerInvoices.FindAsync([invoiceId], ct);
        if (invoice is null || invoice.CustomerEmail is null) return false;
        if (invoice.Status is "Paid") return false;

        var resendAfter = now.AddDays(-7);
        if (invoice.LastOverdueReminderSentAt is not null && invoice.LastOverdueReminderSentAt >= resendAfter) return false;

        var configuration = services.GetRequiredService<IConfiguration>();
        var webBaseUrl = configuration["Frontend:WebBaseUrl"] ?? "http://localhost:4200";

        var daysOverdue = (int)Math.Ceiling((now.Date - invoice.DueDate!.Value.Date).TotalDays);
        var overdueLine = daysOverdue == 1 ? "1 day overdue" : $"{daysOverdue} days overdue";
        var balance = invoice.TotalAmount - invoice.AmountPaid;
        var subject = $"Payment reminder: {invoice.InvoiceNumber} ({overdueLine})";
        var body =
            $"<p>Dear {invoice.CustomerName},</p>" +
            $"<p>This is a reminder that invoice <strong>{invoice.InvoiceNumber}</strong> issued on " +
            $"{invoice.InvoiceDate:dd MMM yyyy} was due on <strong>{invoice.DueDate.Value:dd MMM yyyy}</strong> " +
            $"and is currently <strong>{overdueLine}</strong>.</p>" +
            $"<p>Outstanding balance: <strong>{balance:N2}</strong></p>" +
            $"<p>Please arrange payment at your earliest convenience. If you have already paid, " +
            $"please disregard this reminder.</p>" +
            $"<p>If you have any queries, please reply to this email.</p>";

        var emailSender = services.GetRequiredService<IEmailSender>();
        await emailSender.SendAsync(invoice.CustomerEmail, subject, body, ct, context: "sales.invoice_overdue_reminder");

        invoice.RecordOverdueReminderSent(now);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
