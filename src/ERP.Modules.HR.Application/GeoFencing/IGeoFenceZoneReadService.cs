namespace ERP.Modules.HR.Application.GeoFencing;

public interface IGeoFenceZoneReadService
{
    Task<IReadOnlyList<GeoFenceZoneDto>> GetAll(CancellationToken cancellationToken);
}
