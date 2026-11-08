using MediatR;

namespace ERP.Modules.HR.Application.GeoFencing.CreateGeoFenceZone;

public record CreateGeoFenceZoneCommand(
    string Name,
    double Latitude,
    double Longitude,
    int RadiusMeters,
    Guid? BranchId = null) : IRequest<Guid>;
