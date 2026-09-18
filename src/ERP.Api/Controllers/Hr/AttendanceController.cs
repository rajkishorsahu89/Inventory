using ERP.Modules.HR.Application.Attendance.CheckIn;
using ERP.Modules.HR.Application.Attendance.CheckOut;
using ERP.Modules.HR.Application.Attendance.CreateManualAttendance;
using ERP.Modules.HR.Application.Attendance.GetAttendanceForDate;
using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using ERP.Modules.HR.Application.Attendance.GetAttendanceRecord;
using ERP.Modules.HR.Application.Attendance.GetAttendanceSessionsForRecord;
using ERP.Modules.HR.Application.Attendance.GetAttendanceSummary;
using ERP.Modules.HR.Application.Attendance.RegularizeAttendance;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/attendance")]
[Authorize]
[RequireModule("HR")]
public class AttendanceController : ControllerBase
{
    private readonly IMediator _mediator;

    public AttendanceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("check-in")]
    [RequirePermission("Attendance.CheckIn")]
    public async Task<ActionResult<Guid>> CheckIn(CheckInCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPost("{id:guid}/check-out")]
    [RequirePermission("Attendance.CheckIn")]
    public async Task<IActionResult> CheckOut(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CheckOutCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet("employee/{employeeId:guid}")]
    [RequirePermission("Attendance.View")]
    public async Task<ActionResult<IReadOnlyList<AttendanceRecordDto>>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAttendanceForEmployeeQuery(employeeId), cancellationToken));

    [HttpGet]
    [RequirePermission("Attendance.View")]
    public async Task<ActionResult<IReadOnlyList<AttendanceRecordDto>>> GetForDate(
        [FromQuery] DateOnly? date, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAttendanceForDateQuery(date ?? DateOnly.FromDateTime(DateTime.UtcNow)), cancellationToken));

    [HttpGet("{id:guid}")]
    [RequirePermission("Attendance.View")]
    public async Task<ActionResult<AttendanceRecordDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var record = await _mediator.Send(new GetAttendanceRecordQuery(id), cancellationToken);
        return record is null ? NotFound() : Ok(record);
    }

    [HttpGet("{id:guid}/sessions")]
    [RequirePermission("Attendance.View")]
    public async Task<ActionResult<IReadOnlyList<AttendanceSessionDto>>> GetSessions(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAttendanceSessionsForRecordQuery(id), cancellationToken));

    [HttpGet("summary")]
    [RequirePermission("Attendance.View")]
    public async Task<ActionResult<AttendanceSummaryDto>> GetSummary([FromQuery] int year, [FromQuery] int month, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAttendanceSummaryQuery(year, month), cancellationToken));

    [HttpPost("manual")]
    [RequirePermission("Attendance.Manage")]
    public async Task<ActionResult<Guid>> CreateManual(CreateManualAttendanceCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPost("{id:guid}/regularize")]
    [RequirePermission("Attendance.Manage")]
    public async Task<IActionResult> Regularize(Guid id, RegularizeAttendanceRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RegularizeAttendanceCommand(id, body.CheckInAt, body.CheckOutAt), cancellationToken);
        return NoContent();
    }
}

public record RegularizeAttendanceRequest(DateTime CheckInAt, DateTime? CheckOutAt);
