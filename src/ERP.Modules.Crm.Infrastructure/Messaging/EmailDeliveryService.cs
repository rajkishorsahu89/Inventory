using System.Net;
using System.Net.Mail;
using ERP.Modules.Crm.Domain.InboxSettings;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Crm.Infrastructure.Messaging;

public class EmailDeliveryService
{
    private readonly ILogger<EmailDeliveryService> _log;

    public EmailDeliveryService(ILogger<EmailDeliveryService> log) => _log = log;

    public async Task SendAsync(InboxChannelSetting setting, string recipientEmail, string body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(setting.SmtpHost) || string.IsNullOrWhiteSpace(setting.FromAddress))
        {
            _log.LogWarning("Email not configured — message not delivered to {Email}", recipientEmail);
            return;
        }

        using var client = new SmtpClient(setting.SmtpHost, setting.SmtpPort ?? 587)
        {
            EnableSsl = setting.SmtpUseSsl,
            Credentials = new NetworkCredential(setting.SmtpUser, setting.SmtpPassword),
        };

        var from = new MailAddress(setting.FromAddress, setting.FromName ?? setting.FromAddress);
        var to = new MailAddress(recipientEmail);

        using var msg = new MailMessage(from, to)
        {
            Body = body,
            IsBodyHtml = false,
        };

        try
        {
            await client.SendMailAsync(msg, ct);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Email send failed to {Email}", recipientEmail);
        }
    }
}
