namespace ERP.Platform.Email;

public record EmailAttachment(string FileName, string ContentType, byte[] Content);

public interface IEmailSender
{
    // context is a short machine-readable label for what triggered this email
    // (e.g. "user.invited", "recruitment.offer_extended") — purely for the
    // Communications admin log (see PersistingEmailSender); callers that don't
    // pass one still get logged, just without a labeled reason.
    Task SendAsync(
        string toEmail, string subject, string htmlBody, CancellationToken cancellationToken,
        IReadOnlyList<EmailAttachment>? attachments = null, string? context = null);
}
