namespace ERP.Platform.Email;

public record EmailAttachment(string FileName, string ContentType, byte[] Content);

public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken, IReadOnlyList<EmailAttachment>? attachments = null);
}
