using MediatR;

namespace ERP.Modules.HR.Application.GeoFencing.CreateGeoFenceZone;

public record CreateGeoFenceZoneCommand(
    string Name,
    double Latitude,
    double Longitude,
    int RadiusMeters) : IRequest<Guid>;
