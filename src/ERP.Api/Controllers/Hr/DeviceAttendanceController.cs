using ERP.Modules.HR.Application.Attendance.RecordDevicePunch;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// Punch ingestion for physical biometric devices — a wholly separate controller
// from BiometricDevicesController (admin CRUD, normal user JWT) because the caller
// here authenticates under the DeviceAuth scheme, never a user's Bearer token, and
// [Authorize]'s scheme list is class-level. Deliberately no [RequirePermission]: a
// device has no User/RolePermissions row, so that filter would always 403 it (see
// Program.cs's own note on CandidateAuth tokens for the same reasoning).
[ApiController]
[Route("api/hr/attendance")]
[Authorize(AuthenticationSchemes = "DeviceAuth")]
[RequireModule("HR")]
public class DeviceAttendanceController : ControllerBase
{
    private readonly IMediator _mediator;

    public DeviceAttendanceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("device-punch")]
    public async Task<ActionResult<RecordDevicePunchResult>> DevicePunch(DevicePunchRequest request, CancellationToken cancellationToken)
    {
        var deviceIdClaim = User.FindFirst("device_id")?.Value;
        if (!Guid.TryParse(deviceIdClaim, out var deviceId))
            return Unauthorized();

        var result = await _mediator.Send(
            new RecordDevicePunchCommand(deviceId, request.DeviceUserId, request.PunchAt, request.DeviceEventId), cancellationToken);

        return Ok(result);
    }
}

public record DevicePunchRequest(string DeviceUserId, DateTime PunchAt, string? DeviceEventId = null);
