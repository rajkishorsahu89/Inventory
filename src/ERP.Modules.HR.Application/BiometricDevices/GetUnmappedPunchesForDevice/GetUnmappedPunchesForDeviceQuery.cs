using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.GetUnmappedPunchesForDevice;

public record GetUnmappedPunchesForDeviceQuery(Guid DeviceId) : IRequest<IReadOnlyList<UnmappedPunchSummaryDto>>;
