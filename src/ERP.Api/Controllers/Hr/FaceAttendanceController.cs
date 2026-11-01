using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.FaceAttendance;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/face-attendance")]
[Authorize]
[RequireModule("HR")]
public class FaceAttendanceController : ControllerBase
{
    private readonly IFaceAttendanceService _service;
    private readonly ITenantContext _tenant;

    public FaceAttendanceController(IFaceAttendanceService service, ITenantContext tenant)
    {
        _service = service;
        _tenant = tenant;
    }

    // Admin: list who is enrolled
    [HttpGet("enrolled")]
    [RequirePermission("Attendance.View")]
    public async Task<IActionResult> GetEnrolled(CancellationToken ct)
        => Ok(await _service.GetEnrolledAsync(_tenant.TenantId, ct));

    // Admin: enroll (or re-enroll) an employee's face descriptor
    [HttpPost("enroll")]
    [RequirePermission("Attendance.Manage")]
    public async Task<IActionResult> Enroll([FromBody] FaceEnrollRequest body, CancellationToken ct)
    {
        if (body.Descriptor.Length != 128)
            return BadRequest(new { error = "Descriptor must be 128 floats (face-api.js FaceNet)." });

        await _service.EnrollAsync(_tenant.TenantId, body.EmployeeId, body.Descriptor, ct);
        return Ok(new { enrolled = true });
    }

    // Admin: remove an employee's face enrollment
    [HttpDelete("enroll/{employeeId:guid}")]
    [RequirePermission("Attendance.Manage")]
    public async Task<IActionResult> DeleteEnrollment(Guid employeeId, CancellationToken ct)
    {
        await _service.DeleteEnrollmentAsync(_tenant.TenantId, employeeId, ct);
        return NoContent();
    }

    // Kiosk: verify a face and clock in/out
    [HttpPost("verify")]
    [RequirePermission("Attendance.CheckIn")]
    public async Task<IActionResult> Verify([FromBody] FaceVerifyRequest body, CancellationToken ct)
    {
        if (body.Descriptor.Length != 128)
            return BadRequest(new { error = "Descriptor must be 128 floats." });

        var result = await _service.VerifyAndClockAsync(_tenant.TenantId, body.Descriptor, body.Source, body.Latitude, body.Longitude, body.Preview, ct);
        if (!result.Matched)
            return Ok(new { matched = false, message = "Face not recognised." });

        return Ok(new
        {
            matched = true,
            checkedOut = result.AttendanceAction is "CheckedOut" or "WouldCheckOut",
            employeeId = result.EmployeeId,
            employeeName = result.EmployeeName,
            action = result.AttendanceAction,
            distance = result.Distance,
            checkedInAt = result.CheckedInAt,
        });
    }
}
