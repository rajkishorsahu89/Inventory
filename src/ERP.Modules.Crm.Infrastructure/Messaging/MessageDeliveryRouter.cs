using ERP.Modules.Crm.Application.Conversations;
using ERP.Modules.Crm.Domain.Conversations;
using ERP.Modules.Crm.Domain.InboxSettings;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Crm.Infrastructure.Messaging;

public class MessageDeliveryRouter : IMessageDeliveryService
{
    private readonly IInboxChannelSettingRepository _settingsRepo;
    private readonly WhatsAppDeliveryService _whatsApp;
    private readonly InstagramDeliveryService _instagram;
    private readonly EmailDeliveryService _email;
    private readonly ILogger<MessageDeliveryRouter> _log;

    public MessageDeliveryRouter(
        IInboxChannelSettingRepository settingsRepo,
        WhatsAppDeliveryService whatsApp,
        InstagramDeliveryService instagram,
        EmailDeliveryService email,
        ILogger<MessageDeliveryRouter> log)
    {
        _settingsRepo = settingsRepo;
        _whatsApp = whatsApp;
        _instagram = instagram;
        _email = email;
        _log = log;
    }

    public async Task<(string? ExternalId, string? Error)> DeliverAsync(
        Channel channel, string recipientExternalId, string body, Guid tenantId,
        string? attachmentUrl, string? attachmentType,
        string? templateName, string? templateLanguage,
        CancellationToken ct)
    {
        var setting = await _settingsRepo.GetByChannelAsync(channel, ct);

        if (setting is null || !setting.IsEnabled)
        {
            _log.LogWarning("Channel {Channel} is not configured or disabled — skipping delivery.", channel);
            return (null, $"{channel} channel is not configured or is disabled.");
        }

        return channel switch
        {
            Channel.WhatsApp  => await _whatsApp.SendAsync(setting, recipientExternalId, body, ct, attachmentUrl, attachmentType, templateName, templateLanguage),
            Channel.Instagram => await _instagram.SendAsync(setting, recipientExternalId, body, ct, attachmentUrl),
            Channel.Email     => await _email.SendAsync(setting, recipientExternalId, body, ct, attachmentUrl, attachmentType),
            _                 => (null, null),
        };
    }

    public async Task<(string? ExternalId, string? Error)> DeliverInteractiveListAsync(
        Channel channel, string recipientExternalId, string bodyText,
        string listButtonText, string listSectionsJson, Guid tenantId, CancellationToken ct)
    {
        if (channel != Channel.WhatsApp)
            return (null, "Interactive list messages are only supported on WhatsApp.");

        var setting = await _settingsRepo.GetByChannelAsync(channel, ct);
        if (setting is null || !setting.IsEnabled)
            return (null, "WhatsApp channel is not configured or is disabled.");

        return await _whatsApp.SendInteractiveListAsync(setting, recipientExternalId, bodyText, listButtonText, listSectionsJson, ct);
    }
}
