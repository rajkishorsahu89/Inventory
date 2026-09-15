using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.RegisterDevice;

public record RegisterDeviceCommand(
    string Label,
    Guid? BranchId,
    BiometricDeviceProvider Provider,
    BiometricDeviceSyncMode SyncMode,
    // Raw plaintext, only meaningful when SyncMode == ScheduledPull — the handler
    // encrypts it via ISecretProtector before it ever reaches the domain entity.
    string? VendorApiCredential = null) : IRequest<RegisterDeviceResult>;
