using ERP.BuildingBlocks.Devices;
using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.BiometricDevices;

// A configured physical attendance device. Devices push punches to us (see
// BiometricPunchEvent/DeviceAuth) — this entity is the admin-facing config +
// credential record, not a punch log itself.
public class BiometricDevice : Entity
{
    public string Label { get; private set; } = null!;
    public Guid? BranchId { get; private set; }
    public BiometricDeviceProvider Provider { get; private set; }
    public BiometricDeviceSyncMode SyncMode { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public bool IsEnabled { get; private set; }
    public DateTime? LastSyncedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // Encrypted (reversible), never hashed — unlike TokenHash, which we only ever
    // compare, this is a credential we need to send back out to the vendor's own
    // API for scheduled-pull sync, so it must be retrievable. Protection/
    // decryption happens in Application via ISecretProtector — Domain never sees
    // the plaintext or knows how it's encrypted. Only relevant when
    // SyncMode == ScheduledPull; harmless if set on a Push device, just unused.
    public string? VendorApiCredentialProtected { get; private set; }

    private BiometricDevice()
    {
        // EF Core
    }

    // Returns the raw token alongside the entity — this is the only place (besides
    // RegenerateToken) it's ever produced. Callers must hand it to the admin once
    // and never persist or log it themselves; only TokenHash is stored.
    public static (BiometricDevice Device, string RawToken) Register(
        Guid tenantId, string label, Guid? branchId, BiometricDeviceProvider provider, BiometricDeviceSyncMode syncMode,
        string? vendorApiCredentialProtected = null)
    {
        if (string.IsNullOrWhiteSpace(label))
            throw new DomainException("Device label is required.");

        var (rawToken, hash) = DeviceToken.Generate();

        var device = new BiometricDevice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Label = label,
            BranchId = branchId,
            Provider = provider,
            SyncMode = syncMode,
            TokenHash = hash,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            VendorApiCredentialProtected = vendorApiCredentialProtected
        };

        return (device, rawToken);
    }

    public string RegenerateToken()
    {
        var (rawToken, hash) = DeviceToken.Generate();
        TokenHash = hash;
        return rawToken;
    }

    public void UpdateConfig(string label, Guid? branchId, BiometricDeviceSyncMode syncMode)
    {
        if (string.IsNullOrWhiteSpace(label))
            throw new DomainException("Device label is required.");

        Label = label;
        BranchId = branchId;
        SyncMode = syncMode;
    }

    // null clears it (e.g. switching a device off Scheduled Pull, or an admin
    // deliberately removing a stored credential).
    public void SetVendorApiCredential(string? protectedCredential) => VendorApiCredentialProtected = protectedCredential;

    public void Enable() => IsEnabled = true;

    public void Disable() => IsEnabled = false;

    public void RecordSync() => LastSyncedAt = DateTime.UtcNow;

    // A disabled or scheduled-pull device isn't expected to be pushing anything
    // right now, so staleness only applies to an enabled push-mode device — a
    // simple, explicit 24h threshold (no configurable per-device SLA yet),
    // computed at read time rather than via a background worker (see
    // TrialExpiryWorker for that pattern if proactive alerting is ever needed).
    public bool IsStale(DateTime asOf)
        => IsEnabled && SyncMode == BiometricDeviceSyncMode.Push && (LastSyncedAt ?? CreatedAt) < asOf.AddHours(-24);
}
