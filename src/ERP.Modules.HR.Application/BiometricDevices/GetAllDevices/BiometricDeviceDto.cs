using ERP.Modules.HR.Domain.BiometricDevices;

namespace ERP.Modules.HR.Application.BiometricDevices.GetAllDevices;

public record BiometricDeviceDto(
    Guid Id,
    string Label,
    Guid? BranchId,
    BiometricDeviceProvider Provider,
    BiometricDeviceSyncMode SyncMode,
    bool IsEnabled,
    DateTime? LastSyncedAt,
    int PunchCountToday,
    bool IsStale,
    // Never the credential itself — only whether one is stored, mirroring the
    // "show once, never re-expose" discipline the device token already follows.
    bool HasVendorApiCredential);
