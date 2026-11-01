using MediatR;

namespace ERP.Modules.HR.Application.GeoFencing.GetGeoFenceZones;

public record GetGeoFenceZonesQuery : IRequest<IReadOnlyList<GeoFenceZoneDto>>;
