using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.PullSync;

// A thin MediatR wrapper so BiometricDevicesController can call this the same way
// every other controller action calls into Application (_mediator.Send), even
// though the actual work is just IPullSyncService.SyncDevice — the same service
// BiometricPullSyncWorker calls directly (no HTTP request to route through there).
public class SyncDeviceNowCommandHandler : IRequestHandler<SyncDeviceNowCommand, PullSyncResult>
{
    private readonly IPullSyncService _pullSyncService;

    public SyncDeviceNowCommandHandler(IPullSyncService pullSyncService)
    {
        _pullSyncService = pullSyncService;
    }

    public Task<PullSyncResult> Handle(SyncDeviceNowCommand request, CancellationToken cancellationToken)
        => _pullSyncService.SyncDevice(request.DeviceId, cancellationToken);
}
