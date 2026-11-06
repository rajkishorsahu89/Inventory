using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Notifications;

public class NotificationBroadcaster : INotificationBroadcaster
{
    private readonly PlatformDbContext _db;
    private readonly INotificationService _notificationService;

    public NotificationBroadcaster(PlatformDbContext db, INotificationService notificationService)
    {
        _db = db;
        _notificationService = notificationService;
    }

    public async Task BroadcastToTenant(
        Guid tenantId,
        string title,
        string body,
        string? link,
        NotificationCategory category,
        CancellationToken cancellationToken)
    {
        var userIds = await _db.Users
            .Where(u => u.OrganisationId == tenantId && u.IsActive)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        foreach (var userId in userIds)
            await _notificationService.Create(tenantId, userId, title, body, link, category, cancellationToken);
    }
}
