namespace ERP.Platform.Email;

public enum CommunicationStatus
{
    Sent,
    Failed
}

// One row per email the platform has attempted to send, written by
// PersistingEmailSender so every IEmailSender caller is captured automatically
// without each of them needing to remember to log anything itself — same
// "single centralized enforcement point" reasoning as NotificationService's
// mute check. TenantId is nullable: a handful of call sites run before any
// tenant context exists (self-service password-reset request, signup's
// welcome email) or outside the tenant SaaS entirely (Admin Portal platform
// staff accounts) — those rows are still recorded, just not attributable to a
// tenant for a tenant admin's own filtered view. Doubles as the "Email Queue"
// view in the UI (same table, filtered to Status == Failed) — Frappe keeps
// these as two separate doctypes for historical reasons, but there's no real
// send queue here (SendAsync is synchronous, not deferred), so a second
// physical table would just be a duplicate of this one.
public class Communication
{
    public Guid Id { get; private set; }
    public Guid? TenantId { get; private set; }
    public string ToEmail { get; private set; } = null!;
    public string Subject { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public string? Context { get; private set; }
    public string? AttachmentNames { get; private set; }
    public CommunicationStatus Status { get; private set; }
    public string? ErrorMessage { get; private set; }
    public int RetryCount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset LastAttemptAt { get; private set; }

    private Communication()
    {
        // EF Core
    }

    public static Communication Sent(Guid? tenantId, string toEmail, string subject, string body, string? context, string? attachmentNames)
    {
        var now = DateTimeOffset.UtcNow;
        return new Communication
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ToEmail = toEmail,
            Subject = subject,
            Body = body,
            Context = context,
            AttachmentNames = attachmentNames,
            Status = CommunicationStatus.Sent,
            RetryCount = 0,
            CreatedAt = now,
            LastAttemptAt = now
        };
    }

    public static Communication Failed(
        Guid? tenantId, string toEmail, string subject, string body, string? context, string? attachmentNames, string errorMessage)
    {
        var now = DateTimeOffset.UtcNow;
        return new Communication
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ToEmail = toEmail,
            Subject = subject,
            Body = body,
            Context = context,
            AttachmentNames = attachmentNames,
            Status = CommunicationStatus.Failed,
            ErrorMessage = errorMessage,
            RetryCount = 0,
            CreatedAt = now,
            LastAttemptAt = now
        };
    }

    public void RecordResendAttempt(bool succeeded, string? errorMessage)
    {
        RetryCount++;
        LastAttemptAt = DateTimeOffset.UtcNow;
        Status = succeeded ? CommunicationStatus.Sent : CommunicationStatus.Failed;
        ErrorMessage = succeeded ? null : errorMessage;
    }
}
