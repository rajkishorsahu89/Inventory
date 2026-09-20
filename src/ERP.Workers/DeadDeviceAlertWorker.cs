using ERP.Modules.HR.Application;
using ERP.Modules.HR.Domain.BiometricDevices;
using ERP.Modules.HR.Domain.Branches;
using ERP.Platform.Email;
using ERP.Platform.Notifications;
using ERP.Platform.Users;

namespace ERP.Workers;

// Same two-phase shape as BiometricPullSyncWorker: one scope to build a
// cross-tenant worklist, then a fresh scope per device so every tenant-scoped
// repository (BiometricDevice, Branch) runs correctly isolated via
// WorkerTenantContext, exactly as if it were a normal per-request call.
//
// A device only gets alerted once per stale streak — IsStale(now) &&
// StaleAlertSentAt is null — and RecordSync() clears that guard on recovery, so a
// device that goes stale again later gets a fresh alert rather than permanent
// silence after its first outage (see BiometricDevice.cs).
public class DeadDeviceAlertWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeadDeviceAlertWorker> _logger;
    private readonly TimeSpan _interval;

    public DeadDeviceAlertWorker(IServiceScopeFactory scopeFactory, ILogger<DeadDeviceAlertWorker> logger, IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;

        var minutes = configuration.GetValue<int?>("DeadDeviceAlertWorker:IntervalMinutes") ?? 60;
        _interval = TimeSpan.FromMinutes(minutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnce(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "DeadDeviceAlertWorker run failed; will retry next interval.");
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }

    private async Task RunOnce(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        List<(Guid DeviceId, Guid TenantId)> staleDevices;

        using (var listScope = _scopeFactory.CreateScope())
        {
            var deviceRepository = listScope.ServiceProvider.GetRequiredService<IBiometricDeviceRepository>();
            var allDevices = await deviceRepository.GetAllEnabledDevicesAcrossTenants(cancellationToken);
            staleDevices = allDevices
                .Where(d => d.IsStale(now) && d.StaleAlertSentAt is null)
                .Select(d => (d.Id, d.TenantId))
                .ToList();
        }

        if (staleDevices.Count == 0)
            return;

        var alerted = 0;

        foreach (var (deviceId, tenantId) in staleDevices)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var deviceScope = _scopeFactory.CreateScope();
            var tenantContext = deviceScope.ServiceProvider.GetRequiredService<WorkerTenantContext>();
            tenantContext.TenantId = tenantId;

            try
            {
                if (await AlertForDevice(deviceScope.ServiceProvider, deviceId, tenantId, cancellationToken))
                    alerted++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "DeadDeviceAlertWorker failed to alert for device {DeviceId} (tenant {TenantId}).", deviceId, tenantId);
            }
        }

        _logger.LogInformation("DeadDeviceAlertWorker checked {Total} newly-stale device(s): {Alerted} alerted.", staleDevices.Count, alerted);
    }

    private async Task<bool> AlertForDevice(IServiceProvider services, Guid deviceId, Guid tenantId, CancellationToken cancellationToken)
    {
        var deviceRepository = services.GetRequiredService<IBiometricDeviceRepository>();
        var device = await deviceRepository.GetById(deviceId, cancellationToken);
        if (device is null || !device.IsStale(DateTime.UtcNow) || device.StaleAlertSentAt is not null)
            return false; // recovered or already alerted since the worklist was built

        var userService = services.GetRequiredService<IUserService>();
        var recipients = await userService.GetUsersWithPermission(tenantId, "BiometricDevice.Manage", cancellationToken);
        if (recipients.Count == 0)
        {
            _logger.LogWarning("Device {DeviceId} (tenant {TenantId}) is stale but no user holds BiometricDevice.Manage to notify.", deviceId, tenantId);
            return false;
        }

        string? branchName = null;
        if (device.BranchId is { } branchId)
        {
            var branchRepository = services.GetRequiredService<IBranchRepository>();
            branchName = (await branchRepository.GetById(branchId, cancellationToken))?.Name;
        }

        var configuration = services.GetRequiredService<IConfiguration>();
        var webBaseUrl = configuration["Frontend:WebBaseUrl"] ?? "http://localhost:4200";
        var lastSyncedText = device.LastSyncedAt is { } lastSynced ? $"{lastSynced:yyyy-MM-dd HH:mm} UTC" : "never";

        var subject = $"{device.Label} hasn't synced in over 24 hours";
        var body =
            $"<p>The biometric device <strong>{device.Label}</strong> ({device.Provider})" +
            (branchName is not null ? $" at {branchName}" : "") +
            $" hasn't sent a punch or completed a sync since <strong>{lastSyncedText}</strong>.</p>" +
            "<p>Punches from this device won't reach attendance until it's back online — check that it's powered on, " +
            "connected to the network, and still pointed at the correct endpoint and token.</p>" +
            $"<p><a href=\"{webBaseUrl}/organisation/biometric-devices\">View biometric devices</a></p>";

        var emailSender = services.GetRequiredService<IEmailSender>();
        var notificationService = services.GetRequiredService<INotificationService>();
        var inAppBody = $"{device.Label} hasn't synced since {lastSyncedText}. Check that it's powered on and connected.";
        foreach (var recipient in recipients)
        {
            await emailSender.SendAsync(recipient.Email, subject, body, cancellationToken, context: "biometric.device_alert");
            await notificationService.Create(
                tenantId, recipient.Id, subject, inAppBody, "/organisation/biometric-devices", NotificationCategory.DeviceAlert, cancellationToken);
        }

        device.RecordStaleAlertSent();
        var unitOfWork = services.GetRequiredService<IUnitOfWork>();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
