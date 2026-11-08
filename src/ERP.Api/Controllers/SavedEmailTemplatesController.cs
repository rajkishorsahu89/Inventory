using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

// A freely-named library of canned replies an admin builds up and picks from
// when composing an ad hoc email — distinct from EmailTemplatesController,
// which only edits wording for the fixed set of system-triggered emails.
[ApiController]
[Route("api/saved-email-templates")]
[Authorize]
[RequirePermission("Organisation.ManageEmail")]
public class SavedEmailTemplatesController : ControllerBase
{
    private readonly ISavedEmailTemplateService _savedEmailTemplateService;
    private readonly ITenantContext _tenantContext;

    public SavedEmailTemplatesController(ISavedEmailTemplateService savedEmailTemplateService, ITenantContext tenantContext)
    {
        _savedEmailTemplateService = savedEmailTemplateService;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SavedEmailTemplateDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _savedEmailTemplateService.GetAll(_tenantContext.TenantId, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(SaveTemplateRequest body, CancellationToken cancellationToken)
        => Ok(await _savedEmailTemplateService.Create(_tenantContext.TenantId, body.Name, body.Category, body.Subject, body.Body, cancellationToken));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, SaveTemplateRequest body, CancellationToken cancellationToken)
    {
        await _savedEmailTemplateService.Update(_tenantContext.TenantId, id, body.Name, body.Category, body.Subject, body.Body, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _savedEmailTemplateService.Delete(_tenantContext.TenantId, id, cancellationToken);
        return NoContent();
    }
}

public record SaveTemplateRequest(string Name, string Category, string Subject, string Body);
