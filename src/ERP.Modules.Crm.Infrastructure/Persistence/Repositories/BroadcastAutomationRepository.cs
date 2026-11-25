using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Broadcast;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Repositories;

public class BroadcastAutomationRepository : IBroadcastAutomationRepository
{
    private readonly CrmDbContext _db;
    private readonly ITenantContext _tenant;

    public BroadcastAutomationRepository(CrmDbContext db, ITenantContext tenant)
    {
        _db = db; _tenant = tenant;
    }

    public async Task<IReadOnlyList<BroadcastAutomation>> GetAllAsync(CancellationToken ct) =>
        await _db.Set<BroadcastAutomation>()
            .Where(a => a.TenantId == _tenant.TenantId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<BroadcastAutomation>> GetActiveByTriggerAsync(AutomationTriggerEvent trigger, CancellationToken ct) =>
        await _db.Set<BroadcastAutomation>()
            .Where(a => a.TenantId == _tenant.TenantId && a.IsActive && a.TriggerEvent == trigger)
            .ToListAsync(ct);

    public Task<BroadcastAutomation?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _db.Set<BroadcastAutomation>().FirstOrDefaultAsync(a => a.TenantId == _tenant.TenantId && a.Id == id, ct);

    public Task AddAsync(BroadcastAutomation automation, CancellationToken ct) =>
        _db.Set<BroadcastAutomation>().AddAsync(automation, ct).AsTask();

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var a = await GetByIdAsync(id, ct);
        if (a is not null) _db.Set<BroadcastAutomation>().Remove(a);
    }
}
