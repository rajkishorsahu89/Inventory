using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.PlatformAdmin.Application.Organisations;
using ERP.Modules.PlatformAdmin.Application.Organisations.GetOrganisationSubscription;
using ERP.Platform.Authorization;
using ERP.Platform.Entitlement;
using ERP.Platform.Organisations;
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
    private readonly IOrganisationComplianceService _complianceService;
    private readonly IOrganisationProfileService _profileService;

    public OrganisationController(
        IMediator mediator, ITenantContext tenantContext, IEntitlementService entitlementService,
        IOrganisationComplianceService complianceService, IOrganisationProfileService profileService)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _entitlementService = entitlementService;
        _complianceService = complianceService;
        _profileService = profileService;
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

    // PAN/TAN/registered address — the deductor identity compliance exports
    // (Form 16/24Q) print. Reading needs no extra gate (same reasoning as
    // subscription/modules above); editing does, since it's compliance-sensitive
    // data, not just self-info.
    [HttpGet("compliance-profile")]
    public async Task<ActionResult<OrganisationComplianceProfileDto>> GetComplianceProfile(CancellationToken cancellationToken)
    {
        var profile = await _complianceService.Get(_tenantContext.TenantId, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPut("compliance-profile")]
    [RequirePermission("Organisation.ManageComplianceProfile")]
    public async Task<IActionResult> UpdateComplianceProfile(UpdateComplianceProfileRequest body, CancellationToken cancellationToken)
    {
        await _complianceService.Update(_tenantContext.TenantId, body.Pan, body.Tan, body.RegisteredAddress, cancellationToken);
        return NoContent();
    }

    // Display name, logo, timezone, locale — read needs no extra gate (same
    // self-info reasoning as subscription/modules), editing reuses
    // Organisation.ManageComplianceProfile rather than a new permission code,
    // same reasoning RolesController documents for reusing User.Manage: this is
    // the same "org admin settings" surface, and a new code would need
    // backfilling onto every existing tenant's Admin role to actually work.
    [HttpGet("profile")]
    public async Task<ActionResult<OrganisationProfileDto>> GetProfile(CancellationToken cancellationToken)
    {
        var profile = await _profileService.Get(_tenantContext.TenantId, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPut("profile")]
    [RequirePermission("Organisation.ManageComplianceProfile")]
    public async Task<IActionResult> UpdateProfile(UpdateProfileRequest body, CancellationToken cancellationToken)
    {
        await _profileService.Update(_tenantContext.TenantId, body.Name, body.LogoUrl, body.Timezone, body.Locale, cancellationToken);
        return NoContent();
    }
}

public record UpdateComplianceProfileRequest(string? Pan, string? Tan, string? RegisteredAddress);

public record UpdateProfileRequest(string Name, string? LogoUrl, string? Timezone, string? Locale);
