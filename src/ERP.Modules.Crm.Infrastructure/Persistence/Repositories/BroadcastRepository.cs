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
}
