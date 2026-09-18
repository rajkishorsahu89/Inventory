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

    public async Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken, IReadOnlyList<EmailAttachment>? attachments = null)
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
            // Email delivery failing should never take down the request that
            // triggered it (signup, invite, password reset all still need to
            // succeed) - log and move on rather than letting this bubble up as a 500.
            _logger.LogError(ex, "Failed to send email to {ToEmail} via Azure Communication Services.", toEmail);
        }
    }
}
