using Microsoft.Extensions.Logging;

namespace ERP.Platform.Email;

// Dev-only stand-in for AzureEmailSender when no AzureCommunicationServices
// connection string is configured — logs the email that would have been sent
// instead of actually sending it. Same "self-managed fallback, swap for the real
// thing before shared use" shape as JwtTokenIssuer's dev signing key: every caller
// of IEmailSender is written against the real contract, this just isn't the real
// transport.
public class LoggingEmailSender : IEmailSender
{
    private readonly ILogger<LoggingEmailSender> _logger;

    public LoggingEmailSender(ILogger<LoggingEmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(
        string toEmail, string subject, string htmlBody, CancellationToken cancellationToken,
        IReadOnlyList<EmailAttachment>? attachments = null, string? context = null)
    {
        var attachmentSummary = attachments is { Count: > 0 }
            ? string.Join(", ", attachments.Select(a => $"{a.FileName} ({a.Content.Length} bytes)"))
            : "(none)";
        _logger.LogInformation(
            "[DEV EMAIL - not actually sent, no AzureCommunicationServices:ConnectionString configured]\nTo: {ToEmail}\nSubject: {Subject}\nContext: {Context}\nAttachments: {Attachments}\n{Body}",
            toEmail, subject, context ?? "(none)", attachmentSummary, htmlBody);
        return Task.CompletedTask;
    }
}
