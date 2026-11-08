using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/email-accounts")]
[Authorize]
[RequirePermission("Organisation.ManageEmail")]
public class EmailAccountsController : ControllerBase
{
    private readonly IEmailAccountService _emailAccountService;
    private readonly ITenantContext _tenantContext;

    public EmailAccountsController(IEmailAccountService emailAccountService, ITenantContext tenantContext)
    {
        _emailAccountService = emailAccountService;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EmailAccountDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _emailAccountService.GetAll(_tenantContext.TenantId, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateEmailAccountRequest body, CancellationToken cancellationToken)
        => Ok(await _emailAccountService.Create(
            _tenantContext.TenantId, body.Name, body.FromDisplayName, body.Service, body.Domain,
            body.EnableIncoming, body.EnableOutgoing, cancellationToken));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, CreateEmailAccountRequest body, CancellationToken cancellationToken)
    {
        await _emailAccountService.Update(
            _tenantContext.TenantId, id, body.Name, body.FromDisplayName, body.Service, body.Domain,
            body.EnableIncoming, body.EnableOutgoing, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/set-default")]
    public async Task<IActionResult> SetDefault(Guid id, CancellationToken cancellationToken)
    {
        await _emailAccountService.SetDefault(_tenantContext.TenantId, id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _emailAccountService.Delete(_tenantContext.TenantId, id, cancellationToken);
        return NoContent();
    }
}

public record CreateEmailAccountRequest(string Name, string FromDisplayName, string? Service, string? Domain, bool EnableIncoming, bool EnableOutgoing);
