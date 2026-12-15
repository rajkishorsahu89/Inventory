using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.ShiftSwap;
using ERP.Modules.HR.Application.ShiftSwap.GetShiftSwapRequests;
using ERP.Modules.HR.Application.ShiftSwap.ManagerApproveShiftSwap;
using ERP.Modules.HR.Application.ShiftSwap.PeerApproveShiftSwap;
using ERP.Modules.HR.Application.ShiftSwap.RejectShiftSwap;
using ERP.Modules.HR.Application.ShiftSwap.RequestShiftSwap;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/shift-swap")]
[Authorize]
[RequireModule("HR")]
public class ShiftSwapController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUserContext _currentUserContext;

    public ShiftSwapController(IMediator mediator, ICurrentUserContext currentUserContext)
    {
        _mediator = mediator;
        _currentUserContext = currentUserContext;
    }

    [HttpPost]
    [RequirePermission("Employee.View")]
    public new async Task<ActionResult<Guid>> Request(
        RequestShiftSwapBody body, CancellationToken cancellationToken)
    {
        var id = await _mediator.Send(new RequestShiftSwapCommand(
            body.RequestingEmployeeId, body.TargetEmployeeId,
            body.RequestingDate, body.TargetDate, body.Note), cancellationToken);
        return Ok(id);
    }

    [HttpGet]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<ShiftSwapRequestDto>>> GetAll(
        [FromQuery] Guid? employeeId, [FromQuery] bool managerView, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetShiftSwapRequestsQuery(employeeId, managerView), cancellationToken));

    [HttpPost("{id:guid}/peer-approve")]
    [RequirePermission("Employee.View")]
    public async Task<IActionResult> PeerApprove(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new PeerApproveShiftSwapCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/manager-approve")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> ManagerApprove(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ManagerApproveShiftSwapCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Reject(Guid id, RejectShiftSwapBody body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectShiftSwapCommand(id, body.Reason), cancellationToken);
        return NoContent();
    }
}

public record RequestShiftSwapBody(
    Guid RequestingEmployeeId,
    Guid TargetEmployeeId,
    DateOnly RequestingDate,
    DateOnly TargetDate,
    string? Note);

public record RejectShiftSwapBody(string? Reason);
