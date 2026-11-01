using MediatR;

namespace ERP.Modules.HR.Application.GeoFencing.GetGeoFenceZones;

public class GetGeoFenceZonesQueryHandler : IRequestHandler<GetGeoFenceZonesQuery, IReadOnlyList<GeoFenceZoneDto>>
{
    private readonly IGeoFenceZoneReadService _readService;

    public GetGeoFenceZonesQueryHandler(IGeoFenceZoneReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<GeoFenceZoneDto>> Handle(GetGeoFenceZonesQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
