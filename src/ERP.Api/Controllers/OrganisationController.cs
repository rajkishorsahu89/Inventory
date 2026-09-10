using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.PlatformAdmin.Application.Organisations;
using ERP.Modules.PlatformAdmin.Application.Organisations.GetOrganisationSubscription;
using ERP.Platform.Entitlement;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

// Tenant-facing organisation self-info — the logged-in org's own trial/plan status
// and active module list, resolved from its own JWT tenant claim. Distinct from
// Admin Portal's OrganisationsController, which is cross-tenant and
// platform-staff-only; this one deliberately has no [RequireModule]/
// [RequirePermission] gate, since knowing your own status and entitlements
// shouldn't itself depend on already having a module granted.
[ApiController]
[Route("api/organisation")]
[Authorize]
public class OrganisationController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly IEntitlementService _entitlementService;

    public OrganisationController(IMediator mediator, ITenantContext tenantContext, IEntitlementService entitlementService)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _entitlementService = entitlementService;
    }

    [HttpGet("subscription")]
    public async Task<ActionResult<SubscriptionDto>> GetSubscription(CancellationToken cancellationToken)
    {
        var subscription = await _mediator.Send(new GetOrganisationSubscriptionQuery(_tenantContext.TenantId), cancellationToken);
        return subscription is null ? NotFound() : Ok(subscription);
    }

    [HttpGet("modules")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetActiveModules(CancellationToken cancellationToken)
        => Ok(await _entitlementService.GetActiveModules(_tenantContext.TenantId, cancellationToken));
}
