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

    public void MarkSent() { Status = RecipientStatus.Sent; SentAt = DateTime.UtcNow; }
    public void MarkFailed(string error) { Status = RecipientStatus.Failed; ErrorMessage = error; }
    public void ResetForRetry() { Status = RecipientStatus.Pending; ErrorMessage = null; }
}
