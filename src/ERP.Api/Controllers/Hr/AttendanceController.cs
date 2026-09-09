using ERP.Modules.HR.Application.Attendance.CheckIn;
using ERP.Modules.HR.Application.Attendance.CheckOut;
using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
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
}
