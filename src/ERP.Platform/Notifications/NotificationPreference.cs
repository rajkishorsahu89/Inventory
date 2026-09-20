namespace ERP.Platform.Notifications;

// A row's presence means the user has muted that category — absence means
// enabled (the default). Nothing to seed when a new user or category shows up,
// unlike a design that pre-creates one row per category per user.
public class NotificationPreference
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public NotificationCategory Category { get; private set; }

    private NotificationPreference()
    {
        // EF Core
    }

    public static NotificationPreference Mute(Guid tenantId, Guid userId, NotificationCategory category)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            Category = category
        };
}
