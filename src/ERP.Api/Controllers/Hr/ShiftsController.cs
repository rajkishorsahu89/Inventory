using ERP.Modules.HR.Application.Shifts;
using ERP.Modules.HR.Application.Shifts.CreateShift;
using ERP.Modules.HR.Application.Shifts.DeleteShift;
using ERP.Modules.HR.Application.Shifts.GetShifts;
using ERP.Modules.HR.Application.Shifts.UpdateShift;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// Same shape as DepartmentsController/DesignationsController/BranchesController —
// a real, admin-managed lookup employees are assigned to, reusing Employee.View/
// Employee.Update rather than a dedicated Shift.Manage code (consistent with how
// those three don't have their own permission codes either).
[ApiController]
[Route("api/hr/shifts")]
[Authorize]
[RequireModule("HR")]
public class ShiftsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ShiftsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<ShiftDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetShiftsQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("Employee.Update")]
    public async Task<ActionResult<Guid>> Create(CreateShiftCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Update(Guid id, UpdateShiftRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateShiftCommand(id, body.Name, body.StartTime, body.EndTime, body.GraceMinutes), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteShiftCommand(id), cancellationToken);
        return NoContent();
    }
}

public record UpdateShiftRequest(string Name, TimeOnly StartTime, TimeOnly EndTime, int GraceMinutes);
