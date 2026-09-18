namespace ERP.Platform.Notifications;

public record NotificationDto(Guid Id, string Title, string Body, string? Link, bool IsRead, DateTime CreatedAt);

public interface INotificationService
{
    Task Create(Guid tenantId, Guid userId, string title, string body, string? link, CancellationToken cancellationToken);
    Task<IReadOnlyList<NotificationDto>> GetRecent(Guid userId, int take, CancellationToken cancellationToken);
    Task<int> GetUnreadCount(Guid userId, CancellationToken cancellationToken);

    // Scoped to userId, not just id — marking someone else's notification read by
    // guessing their id must never succeed, same shape as UserService.ResetPassword
    // re-checking organisationId rather than trusting the id alone.
    Task MarkRead(Guid userId, Guid id, CancellationToken cancellationToken);
    Task MarkAllRead(Guid userId, CancellationToken cancellationToken);
}
