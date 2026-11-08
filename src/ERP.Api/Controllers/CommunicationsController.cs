using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

// Log of every email the platform has attempted to send for this tenant (see
// PersistingEmailSender) — also serves as the "Email Queue" view in the UI,
// which is just this same list filtered to Status=Failed. Compose lets an
// admin send a brand-new, ad hoc email that isn't tied to any business event.
[ApiController]
[Route("api/communications")]
[Authorize]
[RequirePermission("Organisation.ManageEmail")]
public class CommunicationsController : ControllerBase
{
    private readonly ICommunicationService _communicationService;
    private readonly ITenantContext _tenantContext;

    public CommunicationsController(ICommunicationService communicationService, ITenantContext tenantContext)
    {
        _communicationService = communicationService;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<CommunicationDto>>> GetAll(
        [FromQuery] CommunicationStatus? status,
        [FromQuery] string? search,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
        => Ok(await _communicationService.GetAll(_tenantContext.TenantId, status, search, from, to, page, pageSize, cancellationToken));

    [HttpPost("{id:guid}/resend")]
    public async Task<IActionResult> Resend(Guid id, CancellationToken cancellationToken)
    {
        await _communicationService.Resend(_tenantContext.TenantId, id, cancellationToken);
        return NoContent();
    }

    [HttpPost("compose")]
    public async Task<IActionResult> Compose(ComposeCommunicationRequest body, CancellationToken cancellationToken)
    {
        await _communicationService.Compose(body.ToEmail, body.Subject, body.Body, cancellationToken);
        return NoContent();
    }
}

public record ComposeCommunicationRequest(string ToEmail, string Subject, string Body);
