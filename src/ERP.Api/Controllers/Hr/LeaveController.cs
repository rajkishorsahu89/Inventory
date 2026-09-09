using ERP.Modules.HR.Application.Leave.ApproveLeave;
using ERP.Modules.HR.Application.Leave.CancelLeave;
using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.HR.Application.Leave.RejectLeave;
using ERP.Modules.HR.Application.Leave.RequestLeave;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/leave")]
[Authorize]
[RequireModule("HR")]
public class LeaveController : ControllerBase
{
    private readonly IMediator _mediator;

    public LeaveController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [RequirePermission("Leave.Request")]
    public async Task<ActionResult<Guid>> Create(RequestLeaveCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPost("{id:guid}/approve")]
    [RequirePermission("Leave.Approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ApproveLeaveCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [RequirePermission("Leave.Approve")]
    public async Task<IActionResult> Reject(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectLeaveCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [RequirePermission("Leave.Request")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CancelLeaveCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet("employee/{employeeId:guid}")]
    [RequirePermission("Leave.View")]
    public async Task<ActionResult<IReadOnlyList<LeaveRequestDto>>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetLeaveRequestsForEmployeeQuery(employeeId), cancellationToken));
}
