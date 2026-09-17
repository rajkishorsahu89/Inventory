using MediatR;

namespace ERP.Modules.HR.Application.Attendance.RecordDevicePunch;

// DeviceId comes from the authenticated device's own "device_id" claim (see
// DeviceTokenAuthenticationHandler), never from the request body — a device can
// only ever record punches against itself.
public record RecordDevicePunchCommand(Guid DeviceId, string DeviceUserId, DateTime PunchAt, string? DeviceEventId = null)
    : IRequest<RecordDevicePunchResult>;
