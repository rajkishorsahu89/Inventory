using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.PullSync;

public record SyncDeviceNowCommand(Guid DeviceId) : IRequest<PullSyncResult>;
