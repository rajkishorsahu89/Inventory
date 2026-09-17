using ERP.Modules.Tax.Domain.ProfessionalTaxSlabs;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Repositories;

public class ProfessionalTaxSlabRepository : IProfessionalTaxSlabRepository
{
    private readonly TaxDbContext _db;

    public ProfessionalTaxSlabRepository(TaxDbContext db)
    {
        _db = db;
    }

    public Task<ProfessionalTaxSlab?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.ProfessionalTaxSlabs.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ProfessionalTaxSlab>> GetForTenant(Guid tenantId, string state, CancellationToken cancellationToken)
        => await _db.ProfessionalTaxSlabs
            .Where(s => s.TenantId == tenantId && s.State == state)
            .ToListAsync(cancellationToken);

    public Task Add(ProfessionalTaxSlab slab, CancellationToken cancellationToken)
    {
        _db.ProfessionalTaxSlabs.Add(slab);
        return Task.CompletedTask;
    }

    public Task Remove(ProfessionalTaxSlab slab, CancellationToken cancellationToken)
    {
        _db.ProfessionalTaxSlabs.Remove(slab);
        return Task.CompletedTask;
    }
}
