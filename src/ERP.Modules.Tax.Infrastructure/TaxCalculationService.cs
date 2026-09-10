using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Application.TaxCalculation;
using ERP.Modules.Tax.Domain.TaxSlabs;

namespace ERP.Modules.Tax.Infrastructure;

// Progressive slab-based calculation using the org's configured TaxSlab rows —
// replaces the old SimplifiedTaxCalculationService flat-rate placeholder. If an org
// hasn't configured any slabs yet, falls back to DefaultSlabs below so payroll
// doesn't start failing for every org the moment this shipped — same placeholder
// spirit as before (an explicit approximation, not real tax law), just applied as
// a fallback instead of the only option.
//
// Still deliberately out of scope, same as the class it replaces: old-vs-new
// regime choice, surcharge, health & education cess, HRA exemption, standard
// deduction, Section 80C/80D declarations.
public class TaxCalculationService : ITaxCalculationService
{
    private static readonly (decimal Min, decimal? Max, decimal Rate)[] DefaultSlabs =
    [
        (0m, 25000m, 0m),
        (25000m, 50000m, 0.05m),
        (50000m, null, 0.10m)
    ];

    private readonly ITaxSlabRepository _taxSlabRepository;
    private readonly ITenantContext _tenantContext;

    public TaxCalculationService(ITaxSlabRepository taxSlabRepository, ITenantContext tenantContext)
    {
        _taxSlabRepository = taxSlabRepository;
        _tenantContext = tenantContext;
    }

    public async Task<TaxCalculationResult> Calculate(Guid employeeId, decimal taxableMonthlyIncome, CancellationToken cancellationToken)
    {
        var configured = await _taxSlabRepository.GetAllForTenant(_tenantContext.TenantId, cancellationToken);

        var slabs = configured.Count > 0
            ? configured.OrderBy(s => s.MinIncome).Select(s => (Min: s.MinIncome, Max: s.MaxIncome, s.Rate)).ToArray()
            : DefaultSlabs;

        decimal tax = 0;
        foreach (var slab in slabs)
        {
            if (taxableMonthlyIncome <= slab.Min)
                continue;

            var slabMax = slab.Max ?? decimal.MaxValue;
            var amountInSlab = Math.Min(taxableMonthlyIncome, slabMax) - slab.Min;
            if (amountInSlab > 0)
                tax += amountInSlab * slab.Rate;
        }

        return new TaxCalculationResult(Math.Round(tax, 2));
    }
}
