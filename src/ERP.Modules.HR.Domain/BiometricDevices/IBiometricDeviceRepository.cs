namespace ERP.Modules.HR.Domain.BiometricDevices;

public interface IBiometricDeviceRepository
{
    Task<BiometricDevice?> GetById(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<BiometricDevice>> GetAllForTenant(CancellationToken cancellationToken);

    // The one caller allowed to look up a device with no tenant context yet — this
    // is what DeviceAuth uses to establish one, by hashing the incoming bearer
    // token and matching it against every tenant's devices (bypasses the normal
    // tenant query filter deliberately, same rationale as PublicCareersEndpoint).
    Task<BiometricDevice?> GetByTokenHash(string tokenHash, CancellationToken cancellationToken);

    // The other IgnoreQueryFilters() caller — BiometricPullSyncWorker (ERP.Workers)
    // has no per-request tenant to scope by (there is no request), so it needs
    // every enabled scheduled-pull device across every tenant up front, then
    // processes each one in its own tenant-scoped DI scope.
    Task<IReadOnlyList<BiometricDevice>> GetAllEnabledScheduledPullDevicesAcrossTenants(CancellationToken cancellationToken);

    // Same cross-tenant reasoning, for DeadDeviceAlertWorker — staleness applies to
    // BOTH sync modes (RecordSync() is called on every successful Push AND Pull
    // tick), so unlike the Pull-only worklist above, this one is not SyncMode-filtered.
    Task<IReadOnlyList<BiometricDevice>> GetAllEnabledDevicesAcrossTenants(CancellationToken cancellationToken);

    Task Add(BiometricDevice device, CancellationToken cancellationToken);
}
