using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Conversations;

public class ConversationMessage : Entity
{
    public Guid ConversationId { get; private set; }
    public MessageDirection Direction { get; private set; }
    public string Body { get; private set; } = null!;
    public string SenderName { get; private set; } = null!;
    public DateTime SentAt { get; private set; }

    private ConversationMessage() { }

    internal static ConversationMessage Create(Guid tenantId, Guid conversationId, MessageDirection direction, string body, string senderName)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ConversationId = conversationId,
            Direction = direction,
            Body = body.Trim(),
            SenderName = senderName.Trim(),
            SentAt = DateTime.UtcNow,
        };
}
