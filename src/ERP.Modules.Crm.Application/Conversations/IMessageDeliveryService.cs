using ERP.Modules.Crm.Domain.Conversations;

namespace ERP.Modules.Crm.Application.Conversations;

public interface IMessageDeliveryService
{
    /// <summary>
    /// Delivers an outbound message. Returns (ExternalId, Error): ExternalId is the channel's
    /// message ID (e.g. WhatsApp wamid) for status tracking; Error is the failure reason when null.
    /// </summary>
    Task<(string? ExternalId, string? Error)> DeliverAsync(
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
