using ERP.Modules.HR.Application.Branches;
using ERP.Modules.HR.Application.Branches.CreateBranch;
using ERP.Modules.HR.Application.Branches.DeleteBranch;
using ERP.Modules.HR.Application.Branches.GetBranches;
using ERP.Modules.HR.Application.Branches.UpdateBranch;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/branches")]
[Authorize]
[RequireModule("HR")]
public class BranchesController : ControllerBase
{
    private readonly IMediator _mediator;

    public BranchesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<BranchDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetBranchesQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("Employee.Update")]
    public async Task<ActionResult<Guid>> Create(CreateBranchCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Update(Guid id, UpdateBranchRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateBranchCommand(id, body.Name, body.Latitude, body.Longitude), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteBranchCommand(id), cancellationToken);
        return NoContent();
    }
}

public record UpdateBranchRequest(string Name, double? Latitude, double? Longitude);
