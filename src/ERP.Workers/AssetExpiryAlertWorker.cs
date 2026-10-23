using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Assets.Application;
using ERP.Modules.Assets.Infrastructure.Persistence;
using ERP.Platform.Email;
using ERP.Platform.Notifications;
using ERP.Platform.Users;
using Microsoft.EntityFrameworkCore;

namespace ERP.Workers;

// Runs once daily. For each tenant, finds Active assets whose warranty or insurance
// is expiring within 30 days (or already expired) and hasn't been alerted in the
// last 7 days. Sends one in-app notification + email per recipient per asset.
public class AssetExpiryAlertWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AssetExpiryAlertWorker> _logger;

    public AssetExpiryAlertWorker(IServiceScopeFactory scopeFactory, ILogger<AssetExpiryAlertWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait 30 s on startup so DB migrations can complete before first run.
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await RunOnce(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "AssetExpiryAlertWorker run failed; will retry in 24 h.");
            }
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    private async Task RunOnce(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var alertThreshold = now.AddDays(30);
        var resendAfter = now.AddDays(-7); // re-alert at most once per week

        // Phase 1 — build cross-tenant worklist (bypass query filter with IgnoreQueryFilters).
        List<(Guid AssetId, Guid TenantId, bool IsWarranty)> worklist;
        using (var listScope = _scopeFactory.CreateScope())
        {
            var db = listScope.ServiceProvider.GetRequiredService<AssetsDbContext>();
            var assets = await db.Assets.IgnoreQueryFilters()
                .Where(a => a.Status == "Active")
                .ToListAsync(ct);

            worklist = assets
                .SelectMany(a =>
                {
                    var items = new List<(Guid, Guid, bool)>();
                    if (a.WarrantyExpiry.HasValue && a.WarrantyExpiry.Value <= alertThreshold &&
                        (a.LastWarrantyAlertSentAt is null || a.LastWarrantyAlertSentAt < resendAfter))
                        items.Add((a.Id, a.TenantId, true));
                    if (a.InsuranceExpiry.HasValue && a.InsuranceExpiry.Value <= alertThreshold &&
                        (a.LastInsuranceAlertSentAt is null || a.LastInsuranceAlertSentAt < resendAfter))
                        items.Add((a.Id, a.TenantId, false));
                    return items;
                })
                .ToList();
        }

        if (worklist.Count == 0) return;

        var alerted = 0;
        foreach (var (assetId, tenantId, isWarranty) in worklist)
        {
            ct.ThrowIfCancellationRequested();
            using var scope = _scopeFactory.CreateScope();
            var tenantCtx = scope.ServiceProvider.GetRequiredService<WorkerTenantContext>();
            tenantCtx.TenantId = tenantId;
            try
            {
                if (await AlertForAsset(scope.ServiceProvider, assetId, tenantId, isWarranty, now, ct))
                    alerted++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "AssetExpiryAlertWorker failed for asset {AssetId} (tenant {TenantId}).", assetId, tenantId);
            }
        }

        _logger.LogInformation("AssetExpiryAlertWorker: {Alerted}/{Total} alerts sent.", alerted, worklist.Count);
    }

    private async Task<bool> AlertForAsset(IServiceProvider services, Guid assetId, Guid tenantId, bool isWarranty, DateTime now, CancellationToken ct)
    {
        var db = services.GetRequiredService<AssetsDbContext>();
        var asset = await db.Assets.FindAsync([assetId], ct);
        if (asset is null) return false;

        var expiry = isWarranty ? asset.WarrantyExpiry : asset.InsuranceExpiry;
        if (!expiry.HasValue) return false;

        var resendAfter = now.AddDays(-7);
        var lastSent = isWarranty ? asset.LastWarrantyAlertSentAt : asset.LastInsuranceAlertSentAt;
        if (lastSent is not null && lastSent >= resendAfter) return false; // already sent this week

        var userService = services.GetRequiredService<IUserService>();
        var recipients = await userService.GetUsersWithPermission(tenantId, "Asset.View", ct);
        if (recipients.Count == 0) return false;

        var configuration = services.GetRequiredService<IConfiguration>();
        var webBaseUrl = configuration["Frontend:WebBaseUrl"] ?? "http://localhost:4200";
        var type = isWarranty ? "Warranty" : "Insurance";
        var daysLeft = (int)Math.Ceiling((expiry.Value - now).TotalDays);
        var when = daysLeft < 0 ? $"expired {-daysLeft} days ago" : daysLeft == 0 ? "expires today" : $"expires in {daysLeft} day{(daysLeft == 1 ? "" : "s")}";
        var subject = $"{asset.Name} — {type} {when}";
        var link = $"{webBaseUrl}/assets/{asset.Id}";
        var body =
            $"<p>The {type.ToLower()} for asset <strong>{asset.Name}</strong> ({asset.AssetCode}) <strong>{when}</strong> " +
            $"({expiry.Value:dd MMM yyyy}).</p>" +
            $"<p>Please renew it promptly to avoid coverage gaps.</p>" +
            $"<p><a href=\"{link}\">View asset</a></p>";

        var emailSender = services.GetRequiredService<IEmailSender>();
        var notificationService = services.GetRequiredService<INotificationService>();
        var inAppBody = $"{asset.AssetCode} · {asset.Name}: {type} {when} ({expiry.Value:dd MMM yyyy}).";

        foreach (var recipient in recipients)
        {
            await emailSender.SendAsync(recipient.Email, subject, body, ct, context: "asset.expiry_alert");
            await notificationService.Create(
                tenantId, recipient.Id, subject, inAppBody, $"/assets/{asset.Id}",
                NotificationCategory.AssetDueForDepreciation, ct);
        }

        if (isWarranty) asset.RecordWarrantyAlertSent();
        else asset.RecordInsuranceAlertSent();
        await db.SaveChangesAsync(ct);
        return true;
    }
}
