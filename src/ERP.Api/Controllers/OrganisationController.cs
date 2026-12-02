using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.PlatformAdmin.Application.Organisations;
using ERP.Modules.PlatformAdmin.Application.Organisations.GetOrganisationSubscription;
using ERP.Platform.Authorization;
using ERP.Platform.Entitlement;
using ERP.Platform.Organisations;
using ERP.Platform.Users;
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
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IEntitlementService _entitlementService;
    private readonly IModuleAccessService _moduleAccessService;
    private readonly IOrganisationComplianceService _complianceService;
    private readonly IOrganisationProfileService _profileService;
    private readonly IOrganisationSecurityPolicyService _securityPolicyService;
    private readonly IOrganisationAiSettingsService _aiSettingsService;
    private readonly IOrganisationActivitySettingsService _activitySettingsService;
    private readonly IOrganisationWorkScheduleService _workScheduleService;

    public OrganisationController(
        IMediator mediator, ITenantContext tenantContext, ICurrentUserContext currentUserContext,
        IEntitlementService entitlementService, IModuleAccessService moduleAccessService,
        IOrganisationComplianceService complianceService, IOrganisationProfileService profileService,
        IOrganisationSecurityPolicyService securityPolicyService,
        IOrganisationAiSettingsService aiSettingsService,
        IOrganisationActivitySettingsService activitySettingsService,
        IOrganisationWorkScheduleService workScheduleService)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _entitlementService = entitlementService;
        _moduleAccessService = moduleAccessService;
        _complianceService = complianceService;
        _profileService = profileService;
        _securityPolicyService = securityPolicyService;
        _aiSettingsService = aiSettingsService;
        _activitySettingsService = activitySettingsService;
        _workScheduleService = workScheduleService;
    }

    [HttpGet("subscription")]
    public async Task<ActionResult<SubscriptionDto>> GetSubscription(CancellationToken cancellationToken)
    {
        var subscription = await _mediator.Send(new GetOrganisationSubscriptionQuery(_tenantContext.TenantId), cancellationToken);
        return subscription is null ? NotFound() : Ok(subscription);
    }

    [HttpGet("modules")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetActiveModules(CancellationToken cancellationToken)
    {
        var orgId = _tenantContext.TenantId;
        var userId = _currentUserContext.UserId;

        var orgModules = new HashSet<string>(await _entitlementService.GetActiveModules(orgId, cancellationToken));
        var userModules = await _moduleAccessService.GetUserModuleAccess(orgId, userId, cancellationToken);
        return Ok(userModules.Where(m => orgModules.Contains(m)).ToList());
    }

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
        await _complianceService.Update(_tenantContext.TenantId, body.Pan, body.Tan, body.RegisteredAddress, body.DefaultGstPct, cancellationToken);
        return NoContent();
    }

    [HttpPost("compliance-profile/logo")]
    [Consumes("multipart/form-data")]
    [RequirePermission("Organisation.ManageComplianceProfile")]
    public async Task<IActionResult> UploadComplianceLogo(IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0) return BadRequest("No file provided.");

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, cancellationToken);
        var base64 = Convert.ToBase64String(ms.ToArray());
        var dataUri = $"data:{file.ContentType};base64,{base64}";

        var current = await _profileService.Get(_tenantContext.TenantId, cancellationToken);
        if (current is null) return NotFound("Organisation profile not found.");

        await _profileService.Update(
            _tenantContext.TenantId,
            current.Name, dataUri, current.Timezone, current.Locale, current.Currency,
            current.Phone, current.Email, current.Website, cancellationToken);

        return Ok(new { logoUrl = dataUri });
    }

    [HttpDelete("compliance-profile/logo")]
    [RequirePermission("Organisation.ManageComplianceProfile")]
    public async Task<IActionResult> DeleteComplianceLogo(CancellationToken cancellationToken)
    {
        var current = await _profileService.Get(_tenantContext.TenantId, cancellationToken);
        if (current is null) return NotFound("Organisation profile not found.");

        await _profileService.Update(
            _tenantContext.TenantId,
            current.Name, null, current.Timezone, current.Locale, current.Currency,
            current.Phone, current.Email, current.Website, cancellationToken);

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
        await _profileService.Update(_tenantContext.TenantId, body.Name, body.LogoUrl, body.Timezone, body.Locale, body.Currency,
            body.Phone, body.Email, body.Website, cancellationToken);
        return NoContent();
    }

    // Whether every user in this org must have MFA enabled (§6.6, enforced live by
    // MfaEnforcementFilter). Same read-open/write-gated split and same reused
    // permission as profile/compliance-profile above.
    [HttpGet("security-policy")]
    public async Task<ActionResult<OrganisationSecurityPolicyDto>> GetSecurityPolicy(CancellationToken cancellationToken)
    {
        var policy = await _securityPolicyService.Get(_tenantContext.TenantId, cancellationToken);
        return policy is null ? NotFound() : Ok(policy);
    }

    [HttpPut("security-policy")]
    [RequirePermission("Organisation.ManageComplianceProfile")]
    public async Task<IActionResult> UpdateSecurityPolicy(UpdateSecurityPolicyRequest body, CancellationToken cancellationToken)
    {
        await _securityPolicyService.SetMfaRequirement(_tenantContext.TenantId, body.RequireMfaForAllUsers, cancellationToken);
        return NoContent();
    }

    [HttpPut("security-policy/ip-allowlist")]
    [RequirePermission("Organisation.ManageComplianceProfile")]
    public async Task<IActionResult> UpdateIpAllowlist(UpdateIpAllowlistRequest body, CancellationToken cancellationToken)
    {
        await _securityPolicyService.SetIpAllowlist(_tenantContext.TenantId, body.IpAllowlist, cancellationToken);
        return NoContent();
    }

    // AI feature toggle — read open (same self-info reasoning as the other GET
    // endpoints above), write gated on the same admin permission used throughout
    // this controller.
    [HttpGet("ai-settings")]
    public async Task<ActionResult<OrganisationAiSettingsDto>> GetAiSettings(CancellationToken cancellationToken)
    {
        var settings = await _aiSettingsService.Get(_tenantContext.TenantId, cancellationToken);
        return settings is null ? NotFound() : Ok(settings);
    }

    [HttpPut("ai-settings")]
    [RequirePermission("Organisation.ManageComplianceProfile")]
    public async Task<IActionResult> UpdateAiSettings(UpdateAiSettingsRequest body, CancellationToken cancellationToken)
    {
        await _aiSettingsService.Update(_tenantContext.TenantId, body.AiEnabled, body.EnabledModules, cancellationToken);
        return NoContent();
    }

    [HttpGet("activity-settings")]
    public async Task<ActionResult<OrganisationActivitySettingsDto>> GetActivitySettings(CancellationToken cancellationToken)
    {
        var settings = await _activitySettingsService.Get(_tenantContext.TenantId, cancellationToken);
        return settings is null ? NotFound() : Ok(settings);
    }

    [HttpPut("activity-settings")]
    [RequirePermission("Organisation.ManageComplianceProfile")]
    public async Task<IActionResult> UpdateActivitySettings(UpdateActivitySettingsRequest body, CancellationToken cancellationToken)
    {
        await _activitySettingsService.Update(_tenantContext.TenantId, body.ActivityMonitoringEnabled, body.ActivityWatchSyncEnabled, cancellationToken);
        return NoContent();
    }

    [HttpGet("work-schedule")]
    public async Task<ActionResult<OrganisationWorkScheduleDto>> GetWorkSchedule(CancellationToken cancellationToken)
        => Ok(await _workScheduleService.Get(_tenantContext.TenantId, cancellationToken));

    [HttpPut("work-schedule")]
    [RequirePermission("Organisation.ManageComplianceProfile")]
    public async Task<IActionResult> UpdateWorkSchedule(UpdateWorkScheduleRequest body, CancellationToken cancellationToken)
    {
        await _workScheduleService.Update(_tenantContext.TenantId, body.WorkingDays, cancellationToken);
        return NoContent();
    }
}

public record UpdateComplianceProfileRequest(string? Pan, string? Tan, string? RegisteredAddress, decimal? DefaultGstPct);

public record UpdateProfileRequest(string Name, string? LogoUrl, string? Timezone, string? Locale, string? Currency,
    string? Phone, string? Email, string? Website);

public record UpdateSecurityPolicyRequest(bool RequireMfaForAllUsers);

public record UpdateIpAllowlistRequest(string? IpAllowlist);

public record UpdateAiSettingsRequest(bool AiEnabled, IReadOnlyList<string>? EnabledModules);

public record UpdateActivitySettingsRequest(bool ActivityMonitoringEnabled, bool ActivityWatchSyncEnabled);

public record UpdateWorkScheduleRequest(IReadOnlyList<int> WorkingDays);
