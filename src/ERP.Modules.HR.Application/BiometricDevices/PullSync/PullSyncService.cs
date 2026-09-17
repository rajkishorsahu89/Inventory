using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Security;
using ERP.Modules.HR.Application.Attendance.RecordDevicePunch;
using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.PullSync;

public class PullSyncService : IPullSyncService
{
    private readonly IBiometricDeviceRepository _deviceRepository;
    private readonly IVendorPullClient _vendorPullClient;
    private readonly ISecretProtector _secretProtector;
    private readonly IMediator _mediator;
    private readonly IUnitOfWork _unitOfWork;

    public PullSyncService(
        IBiometricDeviceRepository deviceRepository,
        IVendorPullClient vendorPullClient,
        ISecretProtector secretProtector,
        IMediator mediator,
        IUnitOfWork unitOfWork)
    {
        _deviceRepository = deviceRepository;
        _vendorPullClient = vendorPullClient;
        _secretProtector = secretProtector;
        _mediator = mediator;
        _unitOfWork = unitOfWork;
    }

    public async Task<PullSyncResult> SyncDevice(Guid deviceId, CancellationToken cancellationToken)
    {
        var device = await _deviceRepository.GetById(deviceId, cancellationToken)
            ?? throw new DomainException("Device not found.");

        if (device.SyncMode != BiometricDeviceSyncMode.ScheduledPull)
            return new PullSyncResult(false, 0, "This device is push mode — nothing to pull.");

        if (!device.IsEnabled)
            return new PullSyncResult(false, 0, "This device is disabled.");

        var credential = device.VendorApiCredentialProtected is null
            ? null
            : _secretProtector.Unprotect(device.VendorApiCredentialProtected);

        var result = await _vendorPullClient.PullPunchesSince(device, credential, device.LastSyncedAt, cancellationToken);

        if (!result.Connected)
            return new PullSyncResult(false, 0, result.ErrorMessage);

        // FoldBiometricPunch pairs punches into sessions by alternation, which
        // requires chronological order — a vendor API isn't guaranteed to return
        // punches in PunchAt order, so that's enforced here rather than assumed.
        foreach (var punch in result.Punches.OrderBy(p => p.PunchAt))
            await _mediator.Send(
                new RecordDevicePunchCommand(device.Id, punch.DeviceUserId, punch.PunchAt, punch.DeviceEventId), cancellationToken);

        // RecordDevicePunchCommandHandler already calls RecordSync() per punch it
        // processes — but a successful pull with nothing new to report (a real,
        // common case) would otherwise never stamp LastSyncedAt at all, since the
        // loop above never runs. A response from the vendor, even an empty one,
        // is still real sync activity and should count.
        if (result.Punches.Count == 0)
        {
            device.RecordSync();
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return new PullSyncResult(true, result.Punches.Count, null);
    }
}
