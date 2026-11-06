namespace ERP.Platform.Notifications;

// Sends a notification to every active user of a tenant — same pattern
// AnnouncementService uses, extracted so application-layer handlers don't
// need to reference PlatformDbContext directly.
public interface INotificationBroadcaster
{
    Task BroadcastToTenant(
        Guid tenantId,
        string title,
        string body,
        string? link,
        NotificationCategory category,
        CancellationToken cancellationToken);
}
