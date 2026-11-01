using MediatR;

namespace ERP.Modules.HR.Application.GeoFencing.DeleteGeoFenceZone;

public record DeleteGeoFenceZoneCommand(Guid Id) : IRequest;
