using ERP.Modules.HR.Domain.BiometricDevices;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class BiometricDeviceRepository : IBiometricDeviceRepository
{
    private readonly HrDbContext _db;

    public BiometricDeviceRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<BiometricDevice?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.BiometricDevices.SingleOrDefaultAsync(d => d.Id == id, cancellationToken);

    public async Task<IReadOnlyList<BiometricDevice>> GetAllForTenant(CancellationToken cancellationToken)
        => await _db.BiometricDevices.ToListAsync(cancellationToken);

    // No tenant is known yet at this call site — that's the point of it (DeviceAuth
    // is what establishes one). IgnoreQueryFilters() deliberately bypasses the
    // normal tenant scoping; TokenHash is globally unique (see
    // BiometricDeviceConfiguration) so this stays a single, unambiguous lookup.
    public Task<BiometricDevice?> GetByTokenHash(string tokenHash, CancellationToken cancellationToken)
        => _db.BiometricDevices.IgnoreQueryFilters().SingleOrDefaultAsync(d => d.TokenHash == tokenHash, cancellationToken);

    // Cross-tenant by design — see the interface's own comment. BiometricPullSyncWorker
    // uses this once per tick to build its worklist, then re-scopes per device.
    public async Task<IReadOnlyList<BiometricDevice>> GetAllEnabledScheduledPullDevicesAcrossTenants(CancellationToken cancellationToken)
        => await _db.BiometricDevices.IgnoreQueryFilters()
            .Where(d => d.IsEnabled && d.SyncMode == BiometricDeviceSyncMode.ScheduledPull)
            .ToListAsync(cancellationToken);

    // Cross-tenant by design, same rationale as the Pull-only worklist above — but
    // unfiltered by SyncMode since DeadDeviceAlertWorker cares about every enabled
    // device, Push or Pull.
    public async Task<IReadOnlyList<BiometricDevice>> GetAllEnabledDevicesAcrossTenants(CancellationToken cancellationToken)
        => await _db.BiometricDevices.IgnoreQueryFilters()
            .Where(d => d.IsEnabled)
            .ToListAsync(cancellationToken);

    public Task Add(BiometricDevice device, CancellationToken cancellationToken)
    {
        _db.BiometricDevices.Add(device);
        return Task.CompletedTask;
    }
}
