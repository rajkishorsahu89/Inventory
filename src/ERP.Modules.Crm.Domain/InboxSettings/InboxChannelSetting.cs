using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Conversations;

namespace ERP.Modules.Crm.Domain.InboxSettings;

public class InboxChannelSetting : Entity
{
    public Channel Channel { get; private set; }
    public bool IsEnabled { get; private set; }

    // WhatsApp / Instagram
    public string? AccessToken { get; private set; }
    public string? AppSecret { get; private set; }
    public string? WebhookVerifyToken { get; private set; }

    // WhatsApp-specific
    public string? PhoneNumberId { get; private set; }
    public string? WabaId { get; private set; }

    // Instagram-specific
    public string? PageId { get; private set; }

    // Email (SMTP)
    public string? SmtpHost { get; private set; }
    public int? SmtpPort { get; private set; }
    public bool SmtpUseSsl { get; private set; }
    public string? SmtpUser { get; private set; }
    public string? SmtpPassword { get; private set; }
    public string? FromAddress { get; private set; }
    public string? FromName { get; private set; }

    private InboxChannelSetting() { }

    public static InboxChannelSetting Create(Guid tenantId, Channel channel)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Channel = channel,
            IsEnabled = false,
        };

    public void UpdateWhatsApp(string phoneNumberId, string wabaId, string accessToken, string appSecret, string webhookVerifyToken, bool enabled)
    {
        PhoneNumberId = phoneNumberId.Trim();
        WabaId = string.IsNullOrWhiteSpace(wabaId) ? WabaId : wabaId.Trim();
        AccessToken = accessToken.Trim();
        AppSecret = appSecret.Trim();
        WebhookVerifyToken = webhookVerifyToken.Trim();
        IsEnabled = enabled;
    }

    public void UpdateInstagram(string pageId, string accessToken, string appSecret, string webhookVerifyToken, bool enabled)
    {
        PageId = pageId.Trim();
        AccessToken = accessToken.Trim();
        AppSecret = appSecret.Trim();
        WebhookVerifyToken = webhookVerifyToken.Trim();
        IsEnabled = enabled;
    }

    public void UpdateEmail(string smtpHost, int smtpPort, bool useSsl, string smtpUser, string smtpPassword,
        string fromAddress, string fromName, bool enabled)
    {
        SmtpHost = smtpHost.Trim();
        SmtpPort = smtpPort;
        SmtpUseSsl = useSsl;
        SmtpUser = smtpUser.Trim();
        SmtpPassword = smtpPassword;
        FromAddress = fromAddress.Trim();
        FromName = fromName.Trim();
        IsEnabled = enabled;
    }

    public void Disable() => IsEnabled = false;
}
