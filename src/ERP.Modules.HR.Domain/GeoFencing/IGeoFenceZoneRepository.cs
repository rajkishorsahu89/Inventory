namespace ERP.Modules.HR.Domain.GeoFencing;

public interface IGeoFenceZoneRepository
{
    Task<GeoFenceZone?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<GeoFenceZone>> GetAll(CancellationToken cancellationToken);
    Task<IReadOnlyList<GeoFenceZone>> GetActive(CancellationToken cancellationToken);
    Task Add(GeoFenceZone zone, CancellationToken cancellationToken);
    void Remove(GeoFenceZone zone);
}
