namespace ERP.Platform.Notifications;

public record NotificationDto(Guid Id, string Title, string Body, string? Link, bool IsRead, DateTime CreatedAt, string Category, NotificationAction[]? Actions = null);

public record NotificationPreferenceDto(string Category, bool Enabled);

public interface INotificationService
{
    // A no-op if the recipient has muted this category — checked here, not at
    // the call site, so every trigger point automatically respects preferences
    // without having to remember to check first.
    Task Create(Guid tenantId, Guid userId, string title, string body, string? link, NotificationCategory category, CancellationToken cancellationToken, NotificationAction[]? actions = null);
    Task<IReadOnlyList<NotificationDto>> GetRecent(Guid userId, int take, CancellationToken cancellationToken, IReadOnlySet<NotificationCategory>? excludedCategories = null);
    Task<int> GetUnreadCount(Guid userId, CancellationToken cancellationToken);

    // Scoped to userId, not just id — marking someone else's notification read by
    // guessing their id must never succeed, same shape as UserService.ResetPassword
    // re-checking organisationId rather than trusting the id alone.
    Task MarkRead(Guid userId, Guid id, CancellationToken cancellationToken);
    Task MarkAllRead(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<NotificationPreferenceDto>> GetPreferences(Guid userId, CancellationToken cancellationToken);
    Task SetPreference(Guid tenantId, Guid userId, NotificationCategory category, bool enabled, CancellationToken cancellationToken);

    // Clears action buttons from all notifications whose ActionsJson contains the given URL fragment
    // (e.g. "/adjustment-batches/{id}/"). Called after a batch is approved or rejected so the
    // notification no longer shows stale Approve/Reject buttons.
    Task ClearActionsByUrlFragment(string urlFragment, CancellationToken cancellationToken);
}
