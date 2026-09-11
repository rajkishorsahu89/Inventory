using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.HR.Application.Team.ApproveTeamLeave;
using ERP.Modules.HR.Application.Team.GetMyDirectReports;
using ERP.Modules.HR.Application.Team.GetTeamAttendance;
using ERP.Modules.HR.Application.Team.GetTeamPendingLeave;
using ERP.Modules.HR.Application.Team.RejectTeamLeave;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// The manager tier between Admin (org-wide) and Employee (self only) — see
// PlanCatalog.ManagerRolePermissionCodes. Team.View/Leave.ApproveTeam are scoped by
// construction: every handler here resolves "my direct reports" from
// Employee.ManagerId server-side, never from a caller-supplied employee/team id, so
// there's no parameter to tamper with to see or act on someone else's team.
[ApiController]
[Route("api/hr/team")]
[Authorize]
[RequireModule("HR")]
public class TeamController : ControllerBase
{
    private readonly IMediator _mediator;

    public TeamController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("direct-reports")]
    [RequirePermission("Team.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> GetDirectReports(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetMyDirectReportsQuery(), cancellationToken));

    [HttpGet("attendance")]
    [RequirePermission("Team.View")]
    public async Task<ActionResult<IReadOnlyList<AttendanceRecordDto>>> GetAttendance(
        [FromQuery] DateOnly? date, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetTeamAttendanceQuery(date ?? DateOnly.FromDateTime(DateTime.UtcNow)), cancellationToken));

    [HttpGet("leave/pending")]
    [RequirePermission("Leave.ApproveTeam")]
    public async Task<ActionResult<IReadOnlyList<LeaveRequestDto>>> GetPendingLeave(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetTeamPendingLeaveQuery(), cancellationToken));

    [HttpPost("leave/{id:guid}/approve")]
    [RequirePermission("Leave.ApproveTeam")]
    public async Task<IActionResult> ApproveLeave(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ApproveTeamLeaveCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("leave/{id:guid}/reject")]
    [RequirePermission("Leave.ApproveTeam")]
    public async Task<IActionResult> RejectLeave(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectTeamLeaveCommand(id), cancellationToken);
        return NoContent();
    }
}
