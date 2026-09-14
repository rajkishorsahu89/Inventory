using ERP.Modules.Tax.Application.TaxSlabs;
using ERP.Modules.Tax.Domain.TaxSlabs;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public class TaxSlabReadService : ITaxSlabReadService
{
    private readonly TaxDbContext _db;

    public TaxSlabReadService(TaxDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<TaxSlabDto>> Get(int financialYearStartYear, TaxRegime regime, CancellationToken cancellationToken)
        => await _db.TaxSlabs
            .AsNoTracking()
            .Where(s => s.FinancialYearStartYear == financialYearStartYear && s.Regime == regime)
            .OrderBy(s => s.MinIncome)
            .Select(s => new TaxSlabDto(s.Id, s.FinancialYearStartYear, s.Regime.ToString(), s.MinIncome, s.MaxIncome, s.Rate))
            .ToListAsync(cancellationToken);
}
