using ERP.Modules.HR.Application.Assets;
using ERP.Modules.HR.Domain.Assets;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class AssetReadService : IAssetReadService
{
    private readonly HrDbContext _db;

    public AssetReadService(HrDbContext db)
    {
        _db = db;
    }

    public Task<IReadOnlyList<AssetDto>> GetAll(CancellationToken cancellationToken)
        => Project(_db.Assets.OrderBy(a => a.AssetTag), cancellationToken);

    public Task<IReadOnlyList<AssetDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => Project(_db.Assets.Where(a => a.CurrentEmployeeId == employeeId).OrderBy(a => a.AssetTag), cancellationToken);

    // Materialized in two steps rather than a LEFT JOIN in one query — CurrentEmployeeId
    // is nullable (an available asset has no holder), and an INNER join would silently
    // drop those rows. Employee count per tenant is small enough that a second
    // in-memory lookup is simpler than getting a LEFT JOIN's translation right.
    private async Task<IReadOnlyList<AssetDto>> Project(IQueryable<Asset> query, CancellationToken cancellationToken)
    {
        var assets = await query.AsNoTracking().ToListAsync(cancellationToken);

        var employeeIds = assets.Where(a => a.CurrentEmployeeId is not null).Select(a => a.CurrentEmployeeId!.Value).Distinct().ToList();
        var employeeNames = await _db.Employees.AsNoTracking()
            .Where(e => employeeIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, e => e.FirstName + " " + e.LastName, cancellationToken);

        return assets.Select(a => new AssetDto(
            a.Id, a.AssetTag, a.Name, a.Category.ToString(), a.SerialNumber, a.Condition.ToString(), a.Status.ToString(),
            a.CurrentEmployeeId,
            a.CurrentEmployeeId is not null && employeeNames.TryGetValue(a.CurrentEmployeeId.Value, out var name) ? name : null,
            a.IssuedAt, a.AcknowledgedAt, a.CreatedAt)).ToList();
    }
}
