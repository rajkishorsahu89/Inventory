using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

// Read-only log of every email the platform has attempted to send for this
// tenant (see PersistingEmailSender) — also serves as the "Email Queue" view
// in the UI, which is just this same list filtered to Status=Failed.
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
    public async Task<ActionResult<IReadOnlyList<CommunicationDto>>> GetAll(
        [FromQuery] CommunicationStatus? status, CancellationToken cancellationToken)
        => Ok(await _communicationService.GetAll(_tenantContext.TenantId, status, cancellationToken));

    [HttpPost("{id:guid}/resend")]
    public async Task<IActionResult> Resend(Guid id, CancellationToken cancellationToken)
    {
        await _communicationService.Resend(_tenantContext.TenantId, id, cancellationToken);
        return NoContent();
    }
}
