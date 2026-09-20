using ERP.Modules.HR.Application.Skills;
using ERP.Modules.HR.Application.Skills.CreateSkill;
using ERP.Modules.HR.Application.Skills.DeleteSkill;
using ERP.Modules.HR.Application.Skills.GetSkills;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// The org's skill catalog — same "real, admin-managed record" reasoning as
// Department/Designation/Shift, reusing Employee.View/Update rather than a new
// permission code, matching that same family of master-data controllers.
[ApiController]
[Route("api/hr/skills")]
[Authorize]
[RequireModule("HR")]
public class SkillsController : ControllerBase
{
    private readonly IMediator _mediator;

    public SkillsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<SkillDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetSkillsQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("Employee.Update")]
    public async Task<ActionResult<Guid>> Create(CreateSkillRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new CreateSkillCommand(body.Name, body.Category), cancellationToken));

    [HttpDelete("{id:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteSkillCommand(id), cancellationToken);
        return NoContent();
    }
}

public record CreateSkillRequest(string Name, string? Category);
