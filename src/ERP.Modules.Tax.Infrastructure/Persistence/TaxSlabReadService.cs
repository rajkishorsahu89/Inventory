using ERP.Modules.Tax.Application.TaxSlabs;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public class TaxSlabReadService : ITaxSlabReadService
{
    private readonly TaxDbContext _db;

    public TaxSlabReadService(TaxDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<TaxSlabDto>> GetAll(CancellationToken cancellationToken)
        => await _db.TaxSlabs
            .AsNoTracking()
            .OrderBy(s => s.MinIncome)
            .Select(s => new TaxSlabDto(s.Id, s.MinIncome, s.MaxIncome, s.Rate))
            .ToListAsync(cancellationToken);
}
