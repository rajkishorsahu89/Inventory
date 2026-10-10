using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Conversations;

public class ConversationMessage : Entity
{
    public Guid ConversationId { get; private set; }
    public MessageDirection Direction { get; private set; }
    public string Body { get; private set; } = string.Empty;
    public string SenderName { get; private set; } = null!;
    public DateTime SentAt { get; private set; }
    public string? AttachmentUrl { get; private set; }
    public string? AttachmentType { get; private set; }
    public bool IsNote { get; private set; }
    public MessageDeliveryStatus DeliveryStatus { get; private set; } = MessageDeliveryStatus.Sent;
    public string? ExternalMessageId { get; private set; }

    private ConversationMessage() { }

    internal static ConversationMessage Create(
        Guid tenantId, Guid conversationId, MessageDirection direction,
        string body, string senderName,
        string? attachmentUrl = null, string? attachmentType = null,
        bool isNote = false)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ConversationId = conversationId,
            Direction = direction,
            Body = body.Trim(),
            SenderName = senderName.Trim(),
            SentAt = DateTime.UtcNow,
            AttachmentUrl = attachmentUrl,
            AttachmentType = attachmentType,
            IsNote = isNote,
            DeliveryStatus = direction == MessageDirection.Outbound && !isNote
                ? MessageDeliveryStatus.Sent
                : MessageDeliveryStatus.Sent,
        };

    public void SetExternalMessageId(string id) => ExternalMessageId = id;

    public void MarkDelivered()
    {
        if (DeliveryStatus == MessageDeliveryStatus.Sent)
            DeliveryStatus = MessageDeliveryStatus.Delivered;
    }

    public void MarkRead() => DeliveryStatus = MessageDeliveryStatus.Read;
}
