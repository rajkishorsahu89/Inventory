using System.Text.Json;

namespace ERP.Platform.Notifications;

// Inline action button attached to a notification (e.g. Approve / Reject for a batch).
// PostUrl  — calls that API endpoint via POST when clicked; null means navigation only.
// Link     — navigates to this route when clicked (used for Reject which needs a reason form).
public record NotificationAction(string Label, string Style, string? PostUrl = null, string? Link = null);

// In-app counterpart to an email — same trigger points as IEmailSender in several
// cases (leave decisions, dead-device alerts), but visible in the app itself for
// a recipient who doesn't check email as often. Scoped to one recipient UserId,
// unlike TenantActivityLog which records an actor's own action for org-wide
// visibility — these are two different audiences for two different questions
// ("what did I do" vs "what happened to me").
public class Notification
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public string Title { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public string? Link { get; private set; }
    public NotificationCategory Category { get; private set; }
    public bool IsRead { get; private set; }
    public string? ActionsJson { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Notification()
    {
        // EF Core
    }

    public NotificationAction[] GetActions()
        => string.IsNullOrEmpty(ActionsJson) ? [] : JsonSerializer.Deserialize<NotificationAction[]>(ActionsJson) ?? [];

    public static Notification Create(Guid tenantId, Guid userId, string title, string body, string? link,
        NotificationCategory category, NotificationAction[]? actions = null)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            Title = title,
            Body = body,
            Link = link,
            Category = category,
            IsRead = false,
            ActionsJson = actions?.Length > 0 ? JsonSerializer.Serialize(actions) : null,
            CreatedAt = DateTime.UtcNow
        };

    public void MarkRead()
    {
        IsRead = true;
    }
}
