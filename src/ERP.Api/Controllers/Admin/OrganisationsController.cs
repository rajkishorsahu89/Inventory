using ERP.Modules.PlatformAdmin.Application.Organisations;
using ERP.Modules.PlatformAdmin.Application.Organisations.ActivateModule;
using ERP.Modules.PlatformAdmin.Application.Organisations.ActivateSubscription;
using ERP.Modules.PlatformAdmin.Application.Organisations.CancelSubscription;
using ERP.Modules.PlatformAdmin.Application.Organisations.DeactivateModule;
using ERP.Modules.PlatformAdmin.Application.Organisations.ExtendTrial;
using ERP.Modules.PlatformAdmin.Application.Organisations.GetOrganisationEntitlements;
using ERP.Modules.PlatformAdmin.Application.Organisations.GetOrganisationSubscription;
using ERP.Modules.PlatformAdmin.Application.Organisations.GetPlatformStats;
using ERP.Modules.PlatformAdmin.Application.Organisations.ListOrganisations;
using ERP.Modules.PlatformAdmin.Application.Organisations.ReactivateSubscription;
using ERP.Modules.PlatformAdmin.Application.Organisations.SuspendSubscription;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Admin;

// Admin Portal MVP (§10 of the architecture plan). [RequirePlatformStaff], not
// [RequireModule]/[RequirePermission] — this is cross-tenant by design, gated by a
// different kind of principal entirely (platform staff, not an org-scoped user).
// AuthenticationSchemes = "AdminAuth" means a customer-org JWT (default scheme)
// cannot even authenticate here, let alone pass the platform-staff claim check.
[ApiController]
[Route("api/admin/organisations")]
[Authorize(AuthenticationSchemes = "AdminAuth")]
[RequirePlatformStaff]
public class OrganisationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrganisationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("stats")]
    public async Task<ActionResult<PlatformStatsDto>> GetStats(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetPlatformStatsQuery(), cancellationToken));

    [HttpGet]
    public async Task<ActionResult<PagedResult<OrganisationSummaryDto>>> List(
        string? search, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        => Ok(await _mediator.Send(new ListOrganisationsQuery(search, page, pageSize), cancellationToken));

    [HttpGet("{id:guid}/modules")]
    public async Task<ActionResult<IReadOnlyList<ModuleEntitlementDto>>> GetEntitlements(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetOrganisationEntitlementsQuery(id), cancellationToken));

    [HttpPost("{id:guid}/modules/{moduleCode}/activate")]
    [RequireSuperAdmin]
    public async Task<IActionResult> ActivateModule(Guid id, string moduleCode, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ActivateModuleCommand(id, moduleCode), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/modules/{moduleCode}/deactivate")]
    [RequireSuperAdmin]
    public async Task<IActionResult> DeactivateModule(Guid id, string moduleCode, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeactivateModuleCommand(id, moduleCode), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/subscription")]
    public async Task<ActionResult<SubscriptionDto>> GetSubscription(Guid id, CancellationToken cancellationToken)
    {
        var subscription = await _mediator.Send(new GetOrganisationSubscriptionQuery(id), cancellationToken);
        return subscription is null ? NotFound() : Ok(subscription);
    }

    [HttpPost("{id:guid}/subscription/extend-trial")]
    [RequireSuperAdmin]
    public async Task<IActionResult> ExtendTrial(Guid id, ExtendTrialRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ExtendTrialCommand(id, body.AdditionalDays), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/subscription/activate")]
    [RequireSuperAdmin]
    public async Task<IActionResult> ActivateSubscription(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ActivateSubscriptionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/subscription/suspend")]
    [RequireSuperAdmin]
    public async Task<IActionResult> SuspendSubscription(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SuspendSubscriptionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/subscription/cancel")]
    [RequireSuperAdmin]
    public async Task<IActionResult> CancelSubscription(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CancelSubscriptionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/subscription/reactivate")]
    [RequireSuperAdmin]
    public async Task<IActionResult> ReactivateSubscription(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ReactivateSubscriptionCommand(id), cancellationToken);
        return NoContent();
    }
}

public record ExtendTrialRequest(int AdditionalDays);
