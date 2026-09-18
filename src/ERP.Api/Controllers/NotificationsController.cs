using ERP.BuildingBlocks.Identity;
using ERP.Platform.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

// Every authenticated user's own notifications — no [RequirePermission], since
// unlike ActivityLogController (an org-admin-only view of everyone's activity)
// this is strictly self-scoped: an employee sees only their own notifications,
// same trust boundary as EssController's "always the caller's own employee record".
[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserContext _currentUserContext;

    public NotificationsController(INotificationService notificationService, ICurrentUserContext currentUserContext)
    {
        _notificationService = notificationService;
        _currentUserContext = currentUserContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> GetRecent(int take, CancellationToken cancellationToken)
        => Ok(await _notificationService.GetRecent(_currentUserContext.UserId, take == 0 ? 30 : take, cancellationToken));

    [HttpGet("unread-count")]
    public async Task<ActionResult<int>> GetUnreadCount(CancellationToken cancellationToken)
        => Ok(await _notificationService.GetUnreadCount(_currentUserContext.UserId, cancellationToken));

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        await _notificationService.MarkRead(_currentUserContext.UserId, id, cancellationToken);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        await _notificationService.MarkAllRead(_currentUserContext.UserId, cancellationToken);
        return NoContent();
    }
}
