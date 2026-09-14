using ERP.Modules.Tax.Domain.TaxSlabs;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Repositories;

public class TaxSlabRepository : ITaxSlabRepository
{
    private readonly TaxDbContext _db;

    public TaxSlabRepository(TaxDbContext db)
    {
        _db = db;
    }

    public Task<TaxSlab?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.TaxSlabs.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TaxSlab>> GetForTenant(Guid tenantId, int financialYearStartYear, TaxRegime regime, CancellationToken cancellationToken)
        => await _db.TaxSlabs
            .Where(s => s.TenantId == tenantId && s.FinancialYearStartYear == financialYearStartYear && s.Regime == regime)
            .ToListAsync(cancellationToken);

    public Task Add(TaxSlab slab, CancellationToken cancellationToken)
    {
        _db.TaxSlabs.Add(slab);
        return Task.CompletedTask;
    }

    public Task Remove(TaxSlab slab, CancellationToken cancellationToken)
    {
        _db.TaxSlabs.Remove(slab);
        return Task.CompletedTask;
    }
}
