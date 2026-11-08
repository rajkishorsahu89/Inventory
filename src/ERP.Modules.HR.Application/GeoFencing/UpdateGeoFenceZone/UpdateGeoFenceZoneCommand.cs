using MediatR;

namespace ERP.Modules.HR.Application.GeoFencing.UpdateGeoFenceZone;

public record UpdateGeoFenceZoneCommand(
    Guid Id,
    string Name,
    double Latitude,
    double Longitude,
    int RadiusMeters,
    bool IsActive,
    Guid? BranchId = null) : IRequest;
