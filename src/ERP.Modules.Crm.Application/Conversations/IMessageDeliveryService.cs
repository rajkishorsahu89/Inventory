using ERP.Modules.Crm.Domain.Conversations;

namespace ERP.Modules.Crm.Application.Conversations;

public interface IMessageDeliveryService
{
    /// <summary>
    /// Delivers an outbound message. Returns the channel's external message ID (e.g. WhatsApp wamid)
    /// so delivery status can be tracked later, or null when unavailable.
    /// </summary>
    Task<string?> DeliverAsync(
        Channel channel,
        string recipientExternalId,
        string body,
        Guid tenantId,
        string? attachmentUrl,
        string? attachmentType,
        string? templateName,
        string? templateLanguage,
        CancellationToken ct);
}
