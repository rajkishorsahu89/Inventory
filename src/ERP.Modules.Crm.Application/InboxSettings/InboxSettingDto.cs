namespace ERP.Modules.Crm.Application.InboxSettings;

public record InboxSettingDto(
    string Channel,
    bool IsEnabled,
    // WhatsApp / Instagram
    string? AccessToken,
    string? AppSecret,
    string? WebhookVerifyToken,
    // WhatsApp
    string? PhoneNumberId,
    string? WabaId,
    // Instagram
    string? PageId,
    // Email
    string? SmtpHost,
    int? SmtpPort,
    bool SmtpUseSsl,
    string? SmtpUser,
    string? SmtpPassword,
    string? FromAddress,
    string? FromName
);
