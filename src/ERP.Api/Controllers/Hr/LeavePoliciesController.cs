using ERP.Modules.HR.Application.Leave;
using ERP.Modules.HR.Application.Leave.CreateLeavePolicy;
using ERP.Modules.HR.Application.Leave.GetLeavePolicies;
using ERP.Modules.HR.Application.Leave.UpdateLeavePolicy;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// Admin catalog of an org's leave types — replaces the old fixed Casual/Sick/
// Earned enum. GetAll always returns a usable list (built-in defaults until this
// tenant configures its own, see LeavePolicyReadService), the same "leave it empty
// to use the built-in table" shape TaxSlabsController already established.
[ApiController]
[Route("api/hr/leave-policies")]
[Authorize]
[RequireModule("HR")]
public class LeavePoliciesController : ControllerBase
{
    private readonly IMediator _mediator;

    public LeavePoliciesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // ESS.View, not Leave.View — this is a read-only reference catalog every
    // employee needs (to pick a type when requesting their own leave), not an
    // admin-only "view everyone's leave" concern.
    [HttpGet]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<IReadOnlyList<LeavePolicyDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetLeavePoliciesQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("Leave.ManagePolicy")]
    public async Task<ActionResult<Guid>> Create(CreateLeavePolicyCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Leave.ManagePolicy")]
    public async Task<IActionResult> Update(Guid id, UpdateLeavePolicyRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateLeavePolicyCommand(id, body.Name, body.AnnualDays, body.CarryForwardLimit, body.IsActive), cancellationToken);
        return NoContent();
    }
}

public record UpdateLeavePolicyRequest(string Name, int AnnualDays, int CarryForwardLimit, bool IsActive);
