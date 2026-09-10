using ERP.Modules.HR.Application.Designations;
using ERP.Modules.HR.Application.Designations.CreateDesignation;
using ERP.Modules.HR.Application.Designations.DeleteDesignation;
using ERP.Modules.HR.Application.Designations.GetDesignations;
using ERP.Modules.HR.Application.Designations.UpdateDesignation;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/designations")]
[Authorize]
[RequireModule("HR")]
public class DesignationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public DesignationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<DesignationDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetDesignationsQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("Employee.Update")]
    public async Task<ActionResult<Guid>> Create(CreateDesignationCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Update(Guid id, UpdateDesignationRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateDesignationCommand(id, body.Name), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteDesignationCommand(id), cancellationToken);
        return NoContent();
    }
}

public record UpdateDesignationRequest(string Name);
