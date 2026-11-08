using ERP.Modules.HR.Application.GeoFencing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class GeoFenceZoneReadService : IGeoFenceZoneReadService
{
    private readonly HrDbContext _context;

    public GeoFenceZoneReadService(HrDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<GeoFenceZoneDto>> GetAll(CancellationToken cancellationToken)
    {
        var zones = await _context.GeoFenceZones.ToListAsync(cancellationToken);
        return zones.Select(z => new GeoFenceZoneDto(z.Id, z.Name, z.Latitude, z.Longitude, z.RadiusMeters, z.IsActive, z.BranchId)).ToList();
    }
}
