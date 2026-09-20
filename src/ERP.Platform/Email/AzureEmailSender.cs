using Azure;
using Azure.Communication.Email;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ERP.Platform.Email;

// Real transactional email via Azure Communication Services — the account's
// verified sender address and connection string live in the
// "AzureCommunicationServices" config section (ConnectionString, SenderAddress),
// same shape as the SQL connection string. Registered instead of
// LoggingEmailSender only once a real ConnectionString is configured (see
// DependencyInjection.AddPlatform) — until then, nothing in this repo can actually
// reach Azure, so the dev fallback carries local testing.
public class AzureEmailSender : IEmailSender
{
    private readonly EmailClient _client;
    private readonly string _senderAddress;
    private readonly ILogger<AzureEmailSender> _logger;

    public AzureEmailSender(IConfiguration configuration, ILogger<AzureEmailSender> logger)
    {
        var section = configuration.GetSection("AzureCommunicationServices");
        _client = new EmailClient(section["ConnectionString"]);
        _senderAddress = section["SenderAddress"]
            ?? throw new InvalidOperationException("AzureCommunicationServices:SenderAddress is not configured.");
        _logger = logger;
    }

    // Lets RequestFailedException propagate — PersistingEmailSender (the outer
    // decorator every caller actually gets injected, see DependencyInjection)
    // is what catches it now, records the failure to the Communications log,
    // and swallows it so the request that triggered this email still succeeds.
    // That used to happen right here, which meant a real delivery failure was
    // invisible to anyone; catching one layer up is what makes it trackable.
    public async Task SendAsync(
        string toEmail, string subject, string htmlBody, CancellationToken cancellationToken,
        IReadOnlyList<EmailAttachment>? attachments = null, string? context = null)
    {
        var content = new EmailContent(subject) { Html = htmlBody };
        var message = new EmailMessage(_senderAddress, toEmail, content);

        if (attachments is not null)
        {
            foreach (var attachment in attachments)
            {
                message.Attachments.Add(new Azure.Communication.Email.EmailAttachment(
                    attachment.FileName, attachment.ContentType, BinaryData.FromBytes(attachment.Content)));
            }
        }

        try
        {
            await _client.SendAsync(WaitUntil.Started, message, cancellationToken);
        }
        catch (RequestFailedException ex)
        {
            _logger.LogError(ex, "Failed to send email to {ToEmail} via Azure Communication Services.", toEmail);
            throw;
        }
    }
}
