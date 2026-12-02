using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Authorization;
using ERP.Platform.Organisations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/organisation/sso")]
[Authorize]
public class SsoController : ControllerBase
{
    private readonly ISsoConfigurationService _ssoService;
    private readonly ITenantContext _tenantContext;

    public SsoController(ISsoConfigurationService ssoService, ITenantContext tenantContext)
    {
        _ssoService = ssoService;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SsoConfigurationDto>>> GetAll(CancellationToken cancellationToken)
    {
        var configs = await _ssoService.GetForOrg(_tenantContext.TenantId, cancellationToken);
        return Ok(configs);
    }

    [HttpPut("{provider}")]
    [RequirePermission("Organisation.ManageComplianceProfile")]
    public async Task<ActionResult<SsoConfigurationDto>> Upsert(
        string provider, UpsertSsoRequest body, CancellationToken cancellationToken)
    {
        if (provider is not ("google" or "microsoft"))
            return BadRequest("Provider must be 'google' or 'microsoft'.");

        var dto = await _ssoService.Upsert(
            _tenantContext.TenantId,
            provider,
            body.ClientId,
            body.ClientSecret,
            body.AadTenantId,
            body.AllowedDomains,
            body.IsEnabled,
            cancellationToken);

        return Ok(dto);
    }

    [HttpDelete("{provider}")]
    [RequirePermission("Organisation.ManageComplianceProfile")]
    public async Task<IActionResult> Delete(string provider, CancellationToken cancellationToken)
    {
        await _ssoService.Delete(_tenantContext.TenantId, provider, cancellationToken);
        return NoContent();
    }
}

public record UpsertSsoRequest(
    string ClientId,
    string ClientSecret,
    string? AadTenantId,
    string? AllowedDomains,
    bool IsEnabled);
