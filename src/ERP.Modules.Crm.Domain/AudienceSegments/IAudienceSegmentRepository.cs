namespace ERP.Modules.Crm.Domain.AudienceSegments;

public interface IAudienceSegmentRepository
{
    Task<IReadOnlyList<AudienceSegment>> GetAllAsync(CancellationToken ct);
    Task<AudienceSegment?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(AudienceSegment segment, CancellationToken ct);
    Task<IReadOnlyList<AudienceSegmentMember>> GetMembersAsync(Guid segmentId, CancellationToken ct);
    Task SetMembersAsync(Guid segmentId, IEnumerable<AudienceSegmentMember> members, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
