namespace ERP.Modules.HR.Domain.GeoFencing;

public interface IGeoFenceZoneRepository
{
    Task<GeoFenceZone?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<GeoFenceZone>> GetAll(CancellationToken cancellationToken);
    Task<IReadOnlyList<GeoFenceZone>> GetActive(CancellationToken cancellationToken);
    // Returns active zones that apply to the given branch (branch-specific zones)
    // plus all org-wide active zones (BranchId == null).
    Task<IReadOnlyList<GeoFenceZone>> GetActiveForBranch(Guid? branchId, CancellationToken cancellationToken);
    Task Add(GeoFenceZone zone, CancellationToken cancellationToken);
    void Remove(GeoFenceZone zone);
}
