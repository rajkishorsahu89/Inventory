using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Broadcast;

public enum RecipientStatus { Pending, Sent, Failed }

public class BroadcastRecipient : Entity
{
    public Guid BroadcastId { get; private set; }
    public Guid? ContactId { get; private set; }
    public string Phone { get; private set; } = null!;
    public string ContactName { get; private set; } = null!;
    public RecipientStatus Status { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTime? SentAt { get; private set; }
    public string? MetaMessageId { get; private set; }
    public DateTime? DeliveredAt { get; private set; }
    public DateTime? ReadAt { get; private set; }
    public bool IsOptedOut { get; private set; }

    private BroadcastRecipient() { }

    public static BroadcastRecipient Create(Guid tenantId, Guid broadcastId, string phone, string contactName, Guid? contactId = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BroadcastId = broadcastId,
            ContactId = contactId,
            Phone = phone,
            ContactName = contactName,
            Status = RecipientStatus.Pending,
        };

    public void MarkSent(string? metaMessageId = null)
    {
        Status = RecipientStatus.Sent;
        SentAt = DateTime.UtcNow;
        MetaMessageId = metaMessageId;
    }

    public void MarkFailed(string error) { Status = RecipientStatus.Failed; ErrorMessage = error; }
    public void ResetForRetry() { Status = RecipientStatus.Pending; ErrorMessage = null; MetaMessageId = null; }

    public void MarkDelivered() { DeliveredAt ??= DateTime.UtcNow; }
    public void MarkRead() { ReadAt ??= DateTime.UtcNow; DeliveredAt ??= DateTime.UtcNow; }
    public void MarkOptedOut() { IsOptedOut = true; }
}
