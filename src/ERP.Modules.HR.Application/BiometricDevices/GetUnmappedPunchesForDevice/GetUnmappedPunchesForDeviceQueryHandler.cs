using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.GetUnmappedPunchesForDevice;

public class GetUnmappedPunchesForDeviceQueryHandler : IRequestHandler<GetUnmappedPunchesForDeviceQuery, IReadOnlyList<UnmappedPunchSummaryDto>>
{
    private readonly IBiometricPunchEventRepository _repository;

    public GetUnmappedPunchesForDeviceQueryHandler(IBiometricPunchEventRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<UnmappedPunchSummaryDto>> Handle(GetUnmappedPunchesForDeviceQuery request, CancellationToken cancellationToken)
    {
        var summaries = await _repository.GetUnmappedDeviceUserIdsForDevice(request.DeviceId, DateTime.UtcNow.AddDays(-7), cancellationToken);
        return summaries.Select(s => new UnmappedPunchSummaryDto(s.DeviceUserId, s.Count, s.LastSeenAt)).ToList();
    }
}
