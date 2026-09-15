using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.UpdateDevice;

public record UpdateDeviceCommand(Guid Id, string Label, Guid? BranchId, BiometricDeviceSyncMode SyncMode) : IRequest;
