using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.RegisterDevice;

public record RegisterDeviceCommand(
    string Label,
    Guid? BranchId,
    BiometricDeviceProvider Provider,
    BiometricDeviceSyncMode SyncMode) : IRequest<RegisterDeviceResult>;
