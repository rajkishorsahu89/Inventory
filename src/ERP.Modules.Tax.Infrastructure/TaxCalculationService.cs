using ERP.BuildingBlocks.MultiTenancy;
using ERP.BuildingBlocks.Time;
using ERP.Modules.Tax.Application.TaxCalculation;
using ERP.Modules.Tax.Domain.TaxSlabs;
using ERP.Modules.Tax.Infrastructure.TaxSlabs;

namespace ERP.Modules.Tax.Infrastructure;

// Progressive slab-based calculation using the org's configured TaxSlab rows for the
// financial year the given pay period falls in. Slabs are now ANNUAL boundaries
// (matching real Indian tax law) instead of the old flat monthly-boundary
// placeholder, scoped by financial year and regime instead of tenant-wide-flat. If
// the org hasn't configured slabs for that FY/regime, falls back to
// DefaultSlabsCatalog.
//
// Regime is hardcoded to Old here — EmployeeTaxDeclaration (which lets an employee
// choose a regime) doesn't exist yet, that's a later phase.
//
// Annualization here is a naive "this month's income x 12" projection — a documented
// interim step, not the final design. It doesn't self-correct for a bonus paid in one
// month (which gets annualized as if that bonus repeats every month). The next phase
// replaces this with YTD-actual + projected-remaining-months, using the same
// (payPeriodMonth, payPeriodYear) inputs already threaded through here plus new
// year-to-date figures — this phase's job is only making slabs annual and FY/regime-
// scoped, not fixing the projection method.
//
// Still deliberately out of scope: cess, standard deduction, HRA exemption, Section
// 80C/80D — those are later phases too.
public class TaxCalculationService : ITaxCalculationService
{
    private readonly ITaxSlabRepository _taxSlabRepository;
    private readonly ITenantContext _tenantContext;

    public TaxCalculationService(ITaxSlabRepository taxSlabRepository, ITenantContext tenantContext)
    {
        _taxSlabRepository = taxSlabRepository;
        _tenantContext = tenantContext;
    }

    public async Task<TaxCalculationResult> Calculate(Guid employeeId, decimal taxableMonthlyIncome, int payPeriodMonth, int payPeriodYear, CancellationToken cancellationToken)
    {
        const TaxRegime regime = TaxRegime.Old;
        var financialYearStartYear = FinancialYear.StartYearFor(payPeriodMonth, payPeriodYear);

        var configured = await _taxSlabRepository.GetForTenant(_tenantContext.TenantId, financialYearStartYear, regime, cancellationToken);

        var slabs = configured.Count > 0
            ? configured.OrderBy(s => s.MinIncome).Select(s => (Min: s.MinIncome, Max: s.MaxIncome, s.Rate)).ToArray()
            : DefaultSlabsCatalog.GetFor(financialYearStartYear, regime);

        var projectedAnnualIncome = taxableMonthlyIncome * 12;

        decimal annualTax = 0;
        foreach (var slab in slabs)
        {
            if (projectedAnnualIncome <= slab.Min)
                continue;

            var slabMax = slab.Max ?? decimal.MaxValue;
            var amountInSlab = Math.Min(projectedAnnualIncome, slabMax) - slab.Min;
            if (amountInSlab > 0)
                annualTax += amountInSlab * slab.Rate;
        }

        return new TaxCalculationResult(Math.Round(annualTax / 12, 2));
    }
}
