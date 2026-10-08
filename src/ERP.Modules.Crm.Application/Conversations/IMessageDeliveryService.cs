using ERP.Modules.Crm.Domain.Conversations;

namespace ERP.Modules.Crm.Application.Conversations;

public interface IMessageDeliveryService
{
    /// <summary>
    /// Delivers an outbound message to the contact on the given channel.
    /// No-ops (logs warning) when the channel is not configured or disabled.
    /// </summary>
    Task DeliverAsync(Channel channel, string recipientExternalId, string body, Guid tenantId, CancellationToken ct);
}
