using ERP.Modules.HR.Application.BiometricDevices.PullSync;
using ERP.Modules.HR.Domain.BiometricDevices;

namespace ERP.Workers;

// Same shape as TrialExpiryWorker: a config-driven interval, each tick creates its
// own DI scope(s) rather than holding one open for the process lifetime.
//
// Unlike TrialExpiryWorker (one PlatformDbContext query, no per-tenant scoping
// needed since Organisation/Subscription entities ARE the tenant boundary), this
// worker's work is genuinely per-tenant: it lists every enabled scheduled-pull
// device across every tenant in one cross-tenant query, then processes each device
// in its own fresh scope with WorkerTenantContext set to that device's TenantId —
// so PullSyncService and everything it calls (RecordDevicePunchCommandHandler,
// the biometric device/mapping/attendance repositories) run with correct,
// isolated tenant scoping exactly as if it were a normal per-request call, even
// though there is no request here at all.
public class BiometricPullSyncWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<BiometricPullSyncWorker> _logger;
    private readonly TimeSpan _interval;

    public BiometricPullSyncWorker(IServiceScopeFactory scopeFactory, ILogger<BiometricPullSyncWorker> logger, IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;

        var minutes = configuration.GetValue<int?>("BiometricPullSyncWorker:IntervalMinutes") ?? 15;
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
                _logger.LogError(ex, "BiometricPullSyncWorker run failed; will retry next interval.");
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }

    private async Task RunOnce(CancellationToken cancellationToken)
    {
        List<(Guid DeviceId, Guid TenantId)> devices;
        using (var listScope = _scopeFactory.CreateScope())
        {
            var deviceRepository = listScope.ServiceProvider.GetRequiredService<IBiometricDeviceRepository>();
            var allDevices = await deviceRepository.GetAllEnabledScheduledPullDevicesAcrossTenants(cancellationToken);
            devices = allDevices.Select(d => (d.Id, d.TenantId)).ToList();
        }

        if (devices.Count == 0)
            return;

        var connected = 0;
        var totalPunches = 0;

        foreach (var (deviceId, tenantId) in devices)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var deviceScope = _scopeFactory.CreateScope();
            var tenantContext = deviceScope.ServiceProvider.GetRequiredService<WorkerTenantContext>();
            tenantContext.TenantId = tenantId;

            try
            {
                var pullSyncService = deviceScope.ServiceProvider.GetRequiredService<IPullSyncService>();
                var result = await pullSyncService.SyncDevice(deviceId, cancellationToken);
                if (result.Connected)
                {
                    connected++;
                    totalPunches += result.PunchesRecorded;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "BiometricPullSyncWorker failed to sync device {DeviceId} (tenant {TenantId}).", deviceId, tenantId);
            }
        }

        _logger.LogInformation(
            "BiometricPullSyncWorker checked {Total} scheduled-pull device(s): {Connected} responded, {Punches} punch(es) recorded.",
            devices.Count, connected, totalPunches);
    }
}
