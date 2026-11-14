using System.Net;
using System.Net.Mail;
using ERP.Modules.Crm.Domain.InboxSettings;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Crm.Infrastructure.Messaging;

public class EmailDeliveryService
{
    private readonly ILogger<EmailDeliveryService> _log;
    private readonly IWebHostEnvironment _env;

    public EmailDeliveryService(ILogger<EmailDeliveryService> log, IWebHostEnvironment env)
    {
        _log = log;
        _env = env;
    }

    public async Task<(string? MessageId, string? Error)> SendAsync(InboxChannelSetting setting, string recipientEmail, string body, CancellationToken ct,
        string? attachmentUrl = null, string? attachmentType = null)
    {
        if (string.IsNullOrWhiteSpace(setting.SmtpHost) || string.IsNullOrWhiteSpace(setting.FromAddress))
        {
            _log.LogWarning("Email not configured — message not delivered to {Email}", recipientEmail);
            return (null, "Email channel is not fully configured (missing SmtpHost or FromAddress).");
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

        // Attach file if URL maps to a local upload path (/uploads/...)
        if (!string.IsNullOrWhiteSpace(attachmentUrl) && attachmentUrl.StartsWith("/uploads/"))
        {
            var localPath = Path.Combine(_env.WebRootPath, attachmentUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(localPath))
                msg.Attachments.Add(new Attachment(localPath));
        }

        try
        {
            await client.SendMailAsync(msg, ct);
            return (null, null);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Email send failed to {Email}", recipientEmail);
            return (null, ex.Message);
        }
    }
}
