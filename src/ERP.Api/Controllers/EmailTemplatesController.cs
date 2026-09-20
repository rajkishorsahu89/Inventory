using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/email-templates")]
[Authorize]
[RequirePermission("Organisation.ManageEmail")]
public class EmailTemplatesController : ControllerBase
{
    private readonly IEmailTemplateService _emailTemplateService;
    private readonly ITenantContext _tenantContext;

    public EmailTemplatesController(IEmailTemplateService emailTemplateService, ITenantContext tenantContext)
    {
        _emailTemplateService = emailTemplateService;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EmailTemplateDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _emailTemplateService.GetAll(_tenantContext.TenantId, cancellationToken));

    [HttpPut("{code}")]
    public async Task<IActionResult> Save(string code, SaveEmailTemplateRequest body, CancellationToken cancellationToken)
    {
        await _emailTemplateService.Save(_tenantContext.TenantId, code, body.Subject, body.Body, cancellationToken);
        return NoContent();
    }

    [HttpPost("{code}/reset")]
    public async Task<IActionResult> ResetToDefault(string code, CancellationToken cancellationToken)
    {
        await _emailTemplateService.ResetToDefault(_tenantContext.TenantId, code, cancellationToken);
        return NoContent();
    }
}

public record SaveEmailTemplateRequest(string Subject, string Body);
