using ERP.Modules.Benefits.Application.PfProfiles.EnrolInPf;
using ERP.Modules.Benefits.Application.PfProfiles.GetAllPfProfiles;
using ERP.Modules.Benefits.Application.PfProfiles.GetPfProfile;
using ERP.Modules.Benefits.Application.PfProfiles.OptOutOfPf;
using ERP.Modules.Benefits.Application.PfProfiles.UpdatePfProfile;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Benefits;

[ApiController]
[Route("api/benefits/pf-profiles")]
[Authorize]
[RequireModule("BENEFITS")] // §3.1: BENEFITS requires PAYROLL
public class PfProfilesController : ControllerBase
{
    private readonly IMediator _mediator;

    public PfProfilesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [RequirePermission("Pf.Enrol")]
    public async Task<ActionResult<Guid>> Enrol(EnrolInPfCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpGet("{employeeId:guid}")]
    [RequirePermission("Pf.View")]
    public async Task<ActionResult<PfProfileDto>> Get(Guid employeeId, CancellationToken cancellationToken)
    {
        var profile = await _mediator.Send(new GetPfProfileQuery(employeeId), cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpGet]
    [RequirePermission("Pf.View")]
    public async Task<ActionResult<IReadOnlyList<PfProfileDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAllPfProfilesQuery(), cancellationToken));

    [HttpPut("{employeeId:guid}")]
    [RequirePermission("Pf.Manage")]
    public async Task<IActionResult> Update(Guid employeeId, [FromBody] UpdatePfProfileRequest request, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdatePfProfileCommand(employeeId, request.Uan, request.PensionApplicable, request.VoluntaryPfPercentage), cancellationToken);
        return NoContent();
    }

    [HttpPost("{employeeId:guid}/opt-out")]
    [RequirePermission("Pf.Manage")]
    public async Task<IActionResult> OptOut(Guid employeeId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new OptOutOfPfCommand(employeeId), cancellationToken);
        return NoContent();
    }
}

public record UpdatePfProfileRequest(string Uan, bool PensionApplicable, decimal VoluntaryPfPercentage);
