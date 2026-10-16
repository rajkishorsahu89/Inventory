using ERP.Modules.Benefits.Application.EsiProfiles.EnrolInEsi;
using ERP.Modules.Benefits.Application.EsiProfiles.GetAllEsiProfiles;
using ERP.Modules.Benefits.Application.EsiProfiles.GetEsiProfile;
using ERP.Modules.Benefits.Application.EsiProfiles.OptOutOfEsi;
using ERP.Modules.Benefits.Application.EsiProfiles.UpdateEsiProfile;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Benefits;

[ApiController]
[Route("api/benefits/esi-profiles")]
[Authorize]
[RequireModule("BENEFITS")] // §3.1: BENEFITS requires PAYROLL
public class EsiProfilesController : ControllerBase
{
    private readonly IMediator _mediator;

    public EsiProfilesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [RequirePermission("Esi.Enrol")]
    public async Task<ActionResult<Guid>> Enrol(EnrolInEsiCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpGet("{employeeId:guid}")]
    [RequirePermission("Esi.View")]
    public async Task<ActionResult<EsiProfileDto>> Get(Guid employeeId, CancellationToken cancellationToken)
    {
        var profile = await _mediator.Send(new GetEsiProfileQuery(employeeId), cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpGet]
    [RequirePermission("Esi.View")]
    public async Task<ActionResult<IReadOnlyList<EsiProfileDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAllEsiProfilesQuery(), cancellationToken));

    [HttpPut("{employeeId:guid}")]
    [RequirePermission("Esi.Manage")]
    public async Task<IActionResult> Update(Guid employeeId, [FromBody] UpdateEsiProfileRequest request, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateEsiProfileCommand(employeeId, request.EsiNumber), cancellationToken);
        return NoContent();
    }

    [HttpPost("{employeeId:guid}/opt-out")]
    [RequirePermission("Esi.Manage")]
    public async Task<IActionResult> OptOut(Guid employeeId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new OptOutOfEsiCommand(employeeId), cancellationToken);
        return NoContent();
    }
}

public record UpdateEsiProfileRequest(string EsiNumber);
