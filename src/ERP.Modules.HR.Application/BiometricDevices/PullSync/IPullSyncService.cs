namespace ERP.Modules.HR.Application.BiometricDevices.PullSync;

// Caller-agnostic on purpose: both the manual "Sync now" action (SyncDeviceNowCommand,
// HTTP-request-scoped) and BiometricPullSyncWorker (ERP.Workers, its own per-device
// tenant-scoped DI scope) call this exact same service — one code path for on-demand
// and scheduled pull, so the frontend's message and the worker's actual behavior can
// never drift apart.
public interface IPullSyncService
{
    Task<PullSyncResult> SyncDevice(Guid deviceId, CancellationToken cancellationToken);
}
