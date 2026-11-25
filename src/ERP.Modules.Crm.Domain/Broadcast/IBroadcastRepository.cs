namespace ERP.Modules.Crm.Domain.Broadcast;

public interface IBroadcastRepository
{
    Task<BroadcastCampaign?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<BroadcastCampaign>> GetAllAsync(CancellationToken ct);
    Task AddAsync(BroadcastCampaign campaign, CancellationToken ct);
    Task AddRecipientsAsync(IEnumerable<BroadcastRecipient> recipients, CancellationToken ct);
    Task<IReadOnlyList<BroadcastRecipient>> GetPendingRecipientsAsync(Guid broadcastId, CancellationToken ct);
    Task<IReadOnlyList<BroadcastRecipient>> GetFailedRecipientsAsync(Guid broadcastId, CancellationToken ct);
    Task<IReadOnlyList<BroadcastRecipient>> GetAllRecipientsAsync(Guid broadcastId, CancellationToken ct);
    Task<IReadOnlyList<BroadcastCampaign>> GetDueScheduledAsync(CancellationToken ct);
    Task<IReadOnlyList<(BroadcastCampaign Campaign, BroadcastRecipient Recipient)>> GetByContactIdAsync(Guid contactId, CancellationToken ct);
    Task<IReadOnlyList<(BroadcastCampaign Campaign, BroadcastRecipient Recipient)>> GetByLeadIdAsync(Guid leadId, CancellationToken ct);
    Task<(BroadcastCampaign? Campaign, BroadcastRecipient? Recipient)> GetRecipientByMetaMessageIdAsync(string metaMessageId, CancellationToken ct);
}
