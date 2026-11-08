namespace ERP.Platform.Email;

public record CommunicationDto(
    Guid Id, string ToEmail, string Subject, string? Context, string? AttachmentNames,
    CommunicationStatus Status, string? ErrorMessage, int RetryCount, DateTimeOffset CreatedAt, DateTimeOffset LastAttemptAt);

public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

public interface ICommunicationService
{
    Task<PagedResult<CommunicationDto>> GetAll(
        Guid tenantId,
        CommunicationStatus? statusFilter,
        string? search,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    // Re-runs the exact original send (subject/body as originally recorded) for
    // a Failed row. Attachments are never persisted (would mean storing every
    // PDF payslip/offer letter byte-for-byte just in case of a resend), so a
    // message that originally had attachments can't be resent this way — the
    // UI disables Resend for those rows rather than silently dropping them.
    Task Resend(Guid tenantId, Guid id, CancellationToken cancellationToken);

    // Sends a brand-new, admin-authored email (not triggered by any business
    // event) — goes through the same PersistingEmailSender every other send
    // does, so it's logged here automatically like anything else.
    Task Compose(string toEmail, string subject, string body, CancellationToken cancellationToken);
}
