using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Broadcast;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Repositories;

public class BroadcastRepository : IBroadcastRepository
{
    private readonly CrmDbContext _db;
    private readonly ITenantContext _tenant;

    public BroadcastRepository(CrmDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public Task<BroadcastCampaign?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _db.Set<BroadcastCampaign>().FirstOrDefaultAsync(c => c.TenantId == _tenant.TenantId && c.Id == id, ct);

    public async Task<IReadOnlyList<BroadcastCampaign>> GetAllAsync(CancellationToken ct) =>
        await _db.Set<BroadcastCampaign>()
            .Where(c => c.TenantId == _tenant.TenantId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(ct);

    public Task AddAsync(BroadcastCampaign campaign, CancellationToken ct) =>
        _db.Set<BroadcastCampaign>().AddAsync(campaign, ct).AsTask();

    public Task AddRecipientsAsync(IEnumerable<BroadcastRecipient> recipients, CancellationToken ct) =>
        _db.Set<BroadcastRecipient>().AddRangeAsync(recipients, ct);

    public async Task<IReadOnlyList<BroadcastRecipient>> GetPendingRecipientsAsync(Guid broadcastId, CancellationToken ct) =>
        await _db.Set<BroadcastRecipient>()
            .Where(r => r.BroadcastId == broadcastId && r.Status == RecipientStatus.Pending)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<BroadcastRecipient>> GetFailedRecipientsAsync(Guid broadcastId, CancellationToken ct) =>
        await _db.Set<BroadcastRecipient>()
            .Where(r => r.BroadcastId == broadcastId && r.Status == RecipientStatus.Failed)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<BroadcastRecipient>> GetAllRecipientsAsync(Guid broadcastId, CancellationToken ct) =>
        await _db.Set<BroadcastRecipient>()
            .Where(r => r.BroadcastId == broadcastId)
            .OrderBy(r => r.ContactName)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<BroadcastCampaign>> GetDueScheduledAsync(CancellationToken ct) =>
        await _db.Set<BroadcastCampaign>()
            .IgnoreQueryFilters()
            .Where(c => c.Status == BroadcastStatus.Draft && c.ScheduledAt != null && c.ScheduledAt <= DateTime.UtcNow)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<(BroadcastCampaign Campaign, BroadcastRecipient Recipient)>> GetByContactIdAsync(Guid contactId, CancellationToken ct)
    {
        var recipients = await _db.Set<BroadcastRecipient>()
            .Where(r => r.ContactId == contactId)
            .ToListAsync(ct);

        if (recipients.Count == 0) return [];

        var campaignIds = recipients.Select(r => r.BroadcastId).Distinct().ToList();
        var campaigns = await _db.Set<BroadcastCampaign>()
            .Where(c => campaignIds.Contains(c.Id))
            .ToListAsync(ct);

        var campaignMap = campaigns.ToDictionary(c => c.Id);
        return recipients
            .Where(r => campaignMap.ContainsKey(r.BroadcastId))
            .Select(r => (campaignMap[r.BroadcastId], r))
            .OrderByDescending(x => x.Item1.CreatedAt)
            .ToList();
    }

    public async Task<IReadOnlyList<(BroadcastCampaign Campaign, BroadcastRecipient Recipient)>> GetByLeadIdAsync(Guid leadId, CancellationToken ct)
    {
        var contactId = await _db.Contacts
            .Where(c => c.LeadId == leadId)
            .Select(c => c.Id)
            .FirstOrDefaultAsync(ct);
        if (contactId == Guid.Empty) return [];
        return await GetByContactIdAsync(contactId, ct);
    }

    public async Task<(BroadcastCampaign? Campaign, BroadcastRecipient? Recipient)> GetRecipientByMetaMessageIdAsync(string metaMessageId, CancellationToken ct)
    {
        var recipient = await _db.Set<BroadcastRecipient>()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.MetaMessageId == metaMessageId, ct);
        if (recipient is null) return (null, null);

        var campaign = await _db.Set<BroadcastCampaign>()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.Id == recipient.BroadcastId, ct);
        return (campaign, recipient);
    }
}
