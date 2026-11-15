using MediatR;

namespace ERP.Modules.Crm.Application.InboxSettings.SaveInboxSetting;

public record SaveInboxSettingCommand(
    string Channel,
    bool IsEnabled,
    string? AccessToken,
    string? AppSecret,
    string? WebhookVerifyToken,
    string? PhoneNumberId,
    string? WabaId,
    string? PageId,
    string? SmtpHost,
    int? SmtpPort,
    bool SmtpUseSsl,
    string? SmtpUser,
    string? SmtpPassword,
    string? FromAddress,
    string? FromName
) : IRequest;
