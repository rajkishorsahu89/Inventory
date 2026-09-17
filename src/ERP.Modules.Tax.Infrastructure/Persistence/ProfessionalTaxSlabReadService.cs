using ERP.Modules.Tax.Application.ProfessionalTaxSlabs;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public class ProfessionalTaxSlabReadService : IProfessionalTaxSlabReadService
{
    private readonly TaxDbContext _db;

    public ProfessionalTaxSlabReadService(TaxDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ProfessionalTaxSlabDto>> Get(string? state, CancellationToken cancellationToken)
        => await _db.ProfessionalTaxSlabs
            .AsNoTracking()
            .Where(s => state == null || s.State == state)
            .OrderBy(s => s.State).ThenBy(s => s.MinIncome)
            .Select(s => new ProfessionalTaxSlabDto(s.Id, s.State, s.MinIncome, s.MaxIncome, s.Amount))
            .ToListAsync(cancellationToken);
}
