using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.AudienceSegments;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Repositories;

public class AudienceSegmentRepository : IAudienceSegmentRepository
{
    private readonly CrmDbContext _db;
    private readonly ITenantContext _tenant;

    public AudienceSegmentRepository(CrmDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<AudienceSegment>> GetAllAsync(CancellationToken ct) =>
        await _db.AudienceSegments
            .OrderBy(s => s.Name)
            .ToListAsync(ct);

    public Task<AudienceSegment?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _db.AudienceSegments.FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task AddAsync(AudienceSegment segment, CancellationToken ct) =>
        _db.AudienceSegments.AddAsync(segment, ct).AsTask();

    public async Task<IReadOnlyList<AudienceSegmentMember>> GetMembersAsync(Guid segmentId, CancellationToken ct) =>
        await _db.AudienceSegmentMembers
            .Where(m => m.SegmentId == segmentId)
            .OrderBy(m => m.ContactName)
            .ToListAsync(ct);

    public async Task SetMembersAsync(Guid segmentId, IEnumerable<AudienceSegmentMember> members, CancellationToken ct)
    {
        var existing = await _db.AudienceSegmentMembers
            .Where(m => m.SegmentId == segmentId)
            .ToListAsync(ct);
        _db.AudienceSegmentMembers.RemoveRange(existing);
        await _db.AudienceSegmentMembers.AddRangeAsync(members, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var segment = await _db.AudienceSegments.FindAsync([id], ct);
        if (segment is null) return;
        var members = await _db.AudienceSegmentMembers.Where(m => m.SegmentId == id).ToListAsync(ct);
        _db.AudienceSegmentMembers.RemoveRange(members);
        _db.AudienceSegments.Remove(segment);
    }

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}
