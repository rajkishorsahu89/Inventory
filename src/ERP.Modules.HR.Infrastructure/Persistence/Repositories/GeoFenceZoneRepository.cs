using ERP.Modules.HR.Domain.GeoFencing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class GeoFenceZoneRepository : IGeoFenceZoneRepository
{
    private readonly HrDbContext _context;

    public GeoFenceZoneRepository(HrDbContext context)
    {
        _context = context;
    }

    public Task<GeoFenceZone?> GetById(Guid id, CancellationToken cancellationToken)
        => _context.GeoFenceZones.FirstOrDefaultAsync(z => z.Id == id, cancellationToken);

    public async Task<IReadOnlyList<GeoFenceZone>> GetAll(CancellationToken cancellationToken)
        => await _context.GeoFenceZones.ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GeoFenceZone>> GetActive(CancellationToken cancellationToken)
        => await _context.GeoFenceZones.Where(z => z.IsActive).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GeoFenceZone>> GetActiveForBranch(Guid? branchId, CancellationToken cancellationToken)
        => await _context.GeoFenceZones
            .Where(z => z.IsActive && (z.BranchId == null || z.BranchId == branchId))
            .ToListAsync(cancellationToken);

    public async Task Add(GeoFenceZone zone, CancellationToken cancellationToken)
        => await _context.GeoFenceZones.AddAsync(zone, cancellationToken);

    public void Remove(GeoFenceZone zone)
        => _context.GeoFenceZones.Remove(zone);
}
