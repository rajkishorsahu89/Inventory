using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Announcements;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

// Org-wide broadcast posts — every authenticated tenant user can read (no
// [RequirePermission] on GET, same reasoning as NotificationsController: this
// is everyone's own feed, just scoped by TenantId instead of UserId). Publishing
// and withdrawing are gated by Organisation.ManageAnnouncements.
[ApiController]
[Route("api/announcements")]
[Authorize]
public class AnnouncementsController : ControllerBase
{
    private readonly IAnnouncementService _announcementService;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public AnnouncementsController(
        IAnnouncementService announcementService, ITenantContext tenantContext, ICurrentUserContext currentUserContext)
    {
        _announcementService = announcementService;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AnnouncementDto>>> GetActive(CancellationToken cancellationToken)
        => Ok(await _announcementService.GetActive(_tenantContext.TenantId, cancellationToken));

    [HttpGet("all")]
    [RequirePermission("Organisation.ManageAnnouncements")]
    public async Task<ActionResult<IReadOnlyList<AnnouncementDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _announcementService.GetAll(_tenantContext.TenantId, cancellationToken));

    [HttpPost]
    [RequirePermission("Organisation.ManageAnnouncements")]
    public async Task<ActionResult<Guid>> Publish(PublishAnnouncementRequest body, CancellationToken cancellationToken)
        => Ok(await _announcementService.Publish(
            _tenantContext.TenantId, body.Title, body.Body, _currentUserContext.UserId, body.ExpiresOn, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Organisation.ManageAnnouncements")]
    public async Task<IActionResult> Update(Guid id, UpdateAnnouncementRequest body, CancellationToken cancellationToken)
    {
        await _announcementService.Update(_tenantContext.TenantId, id, body.Title, body.Body, body.ExpiresOn, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Organisation.ManageAnnouncements")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _announcementService.Delete(_tenantContext.TenantId, id, cancellationToken);
        return NoContent();
    }
}

public record PublishAnnouncementRequest(string Title, string Body, DateOnly? ExpiresOn);
public record UpdateAnnouncementRequest(string Title, string Body, DateOnly? ExpiresOn);
