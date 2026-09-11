using ERP.Modules.HR.Application.Recruitment.Applications;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// Flat by application id, not nested under /job-postings/{id} — advancing,
// rejecting, or hiring an application only ever needs its own id, never the
// posting's.
[ApiController]
[Route("api/hr/applications")]
[Authorize]
[RequireModule("HR")]
public class ApplicationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ApplicationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("{id:guid}/advance")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<IActionResult> Advance(Guid id, AdvanceStageRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new AdvanceApplicationStageCommand(id, body.Stage, body.Notes), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<IActionResult> Reject(Guid id, RejectRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RejectApplicationCommand(id, body.Reason), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/hire")]
    [RequirePermission("Recruitment.Manage")]
    public async Task<ActionResult<Guid>> Hire(Guid id, HireRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new HireApplicationCommand(id, body.DateOfJoining, body.BranchId, body.ManagerId), cancellationToken));
}

public record AdvanceStageRequest(string Stage, string? Notes);

public record RejectRequest(string? Reason);

public record HireRequest(DateOnly DateOfJoining, Guid? BranchId, Guid? ManagerId);
