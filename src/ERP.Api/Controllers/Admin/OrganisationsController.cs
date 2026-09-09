using ERP.Modules.PlatformAdmin.Application.Organisations;
using ERP.Modules.PlatformAdmin.Application.Organisations.ActivateModule;
using ERP.Modules.PlatformAdmin.Application.Organisations.DeactivateModule;
using ERP.Modules.PlatformAdmin.Application.Organisations.GetOrganisationEntitlements;
using ERP.Modules.PlatformAdmin.Application.Organisations.ListOrganisations;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Admin;

// Admin Portal MVP (§10 of the architecture plan). [RequirePlatformStaff], not
// [RequireModule]/[RequirePermission] — this is cross-tenant by design, gated by a
// different kind of principal entirely (platform staff, not an org-scoped user).
[ApiController]
[Route("api/admin/organisations")]
[Authorize]
[RequirePlatformStaff]
public class OrganisationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrganisationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrganisationSummaryDto>>> List(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new ListOrganisationsQuery(), cancellationToken));

    [HttpGet("{id:guid}/modules")]
    public async Task<ActionResult<IReadOnlyList<ModuleEntitlementDto>>> GetEntitlements(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetOrganisationEntitlementsQuery(id), cancellationToken));

    [HttpPost("{id:guid}/modules/{moduleCode}/activate")]
    public async Task<IActionResult> ActivateModule(Guid id, string moduleCode, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ActivateModuleCommand(id, moduleCode), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/modules/{moduleCode}/deactivate")]
    public async Task<IActionResult> DeactivateModule(Guid id, string moduleCode, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeactivateModuleCommand(id, moduleCode), cancellationToken);
        return NoContent();
    }
}
