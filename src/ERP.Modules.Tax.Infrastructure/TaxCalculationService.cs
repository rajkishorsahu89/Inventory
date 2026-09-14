using ERP.BuildingBlocks.MultiTenancy;
using ERP.BuildingBlocks.Time;
using ERP.Modules.Tax.Application.TaxCalculation;
using ERP.Modules.Tax.Domain.TaxDeclarations;
using ERP.Modules.Tax.Domain.TaxSlabs;
using ERP.Modules.Tax.Infrastructure.TaxSlabs;

namespace ERP.Modules.Tax.Infrastructure;

// Progressive slab-based calculation using the org's configured TaxSlab rows for the
// financial year the given pay period falls in, annualized via year-to-date actuals
// plus a projection of the remaining months — not a naive "this month x 12", which
// would wrongly assume a one-off amount like a bonus repeats every month. Method,
// in order:
//   1. Project this FY's total taxable income: what's already been earned in
//      Completed runs so far this year (ytdTaxableIncome), plus this month's actual
//      (taxableMonthlyIncome, which may include a one-off bonus), plus a projection
//      for the months still to come using the RECURRING baseline (no one-off
//      amounts) — so a bonus this month doesn't get assumed to repeat.
//   2. Subtract the standard deduction and, if the employee has a Verified
//      EmployeeTaxDeclaration for this FY, the HRA exemption (least of actual HRA
//      received, rent paid minus 10% of basic, and 50%/40% of basic for a metro/
//      non-metro city) — an unverified or absent declaration means 0 exemption,
//      exactly today's pre-declaration behavior, so this is opt-in, not a breaking
//      change. Walk the FY/regime's annual slabs, apply cess -> the full year's tax
//      liability as currently projected.
//   3. Take this liability's pro-rata share for the months elapsed so far
//      (including this one) and subtract what's already been withheld this FY
//      (ytdTaxDeducted) -> this month's TDS. Every month re-runs this whole
//      calculation, so a bonus (or any income change) self-corrects the remaining
//      months automatically instead of needing a separate year-end true-up.
//
// Regime is hardcoded to Old here — a regime CHOICE on EmployeeTaxDeclaration
// doesn't exist yet, that's a later phase. Section 80C/80D are also a later phase.
public class TaxCalculationService : ITaxCalculationService
{
    private const decimal CessRate = 0.04m;
    private const decimal MetroHraPercent = 0.50m;
    private const decimal NonMetroHraPercent = 0.40m;
    private const decimal HraRentThresholdPercent = 0.10m;

    private readonly ITaxSlabRepository _taxSlabRepository;
    private readonly IEmployeeTaxDeclarationRepository _declarationRepository;
    private readonly ITenantContext _tenantContext;

    public TaxCalculationService(
        ITaxSlabRepository taxSlabRepository, IEmployeeTaxDeclarationRepository declarationRepository, ITenantContext tenantContext)
    {
        _taxSlabRepository = taxSlabRepository;
        _declarationRepository = declarationRepository;
        _tenantContext = tenantContext;
    }

    public async Task<TaxCalculationResult> Calculate(
        Guid employeeId,
        decimal taxableMonthlyIncome,
        decimal recurringMonthlyTaxableIncome,
        decimal ytdTaxableIncome,
        decimal ytdTaxDeducted,
        decimal annualBasic,
        decimal annualHraReceived,
        int payPeriodMonth,
        int payPeriodYear,
        CancellationToken cancellationToken)
    {
        const TaxRegime regime = TaxRegime.Old;
        var financialYearStartYear = FinancialYear.StartYearFor(payPeriodMonth, payPeriodYear);

        var monthsRemainingIncludingThis = FinancialYear.MonthsRemainingInFinancialYear(payPeriodMonth, payPeriodYear);
        var monthsRemainingAfterThis = monthsRemainingIncludingThis - 1;
        var monthsElapsedIncludingThis = 12 - monthsRemainingAfterThis;

        var projectedAnnualIncome = ytdTaxableIncome + taxableMonthlyIncome + (recurringMonthlyTaxableIncome * monthsRemainingAfterThis);

        var standardDeduction = StandardDeductionCatalog.GetFor(financialYearStartYear, regime);
        var hraExemption = await GetHraExemption(employeeId, financialYearStartYear, annualBasic, annualHraReceived, cancellationToken);
        var taxableAnnualIncome = Math.Max(0, projectedAnnualIncome - standardDeduction - hraExemption);

        var configured = await _taxSlabRepository.GetForTenant(_tenantContext.TenantId, financialYearStartYear, regime, cancellationToken);
        var slabs = configured.Count > 0
            ? configured.OrderBy(s => s.MinIncome).Select(s => (Min: s.MinIncome, Max: s.MaxIncome, s.Rate)).ToArray()
            : DefaultSlabsCatalog.GetFor(financialYearStartYear, regime);

        decimal annualTaxBeforeCess = 0;
        foreach (var slab in slabs)
        {
            if (taxableAnnualIncome <= slab.Min)
                continue;

            var slabMax = slab.Max ?? decimal.MaxValue;
            var amountInSlab = Math.Min(taxableAnnualIncome, slabMax) - slab.Min;
            if (amountInSlab > 0)
                annualTaxBeforeCess += amountInSlab * slab.Rate;
        }

        var annualTaxWithCess = annualTaxBeforeCess * (1 + CessRate);
        var cumulativeTaxDueByNow = annualTaxWithCess * monthsElapsedIncludingThis / 12;
        var thisMonthTds = Math.Max(0, cumulativeTaxDueByNow - ytdTaxDeducted);

        return new TaxCalculationResult(Math.Round(thisMonthTds, 2));
    }

    private async Task<decimal> GetHraExemption(
        Guid employeeId, int financialYearStartYear, decimal annualBasic, decimal annualHraReceived, CancellationToken cancellationToken)
    {
        var declaration = await _declarationRepository.GetVerifiedForEmployeeAndFinancialYear(employeeId, financialYearStartYear, cancellationToken);
        if (declaration is null)
            return 0;

        var hraPercentOfBasic = declaration.IsMetroCity ? MetroHraPercent : NonMetroHraPercent;
        var rentMinusThreshold = declaration.RentPaidAnnual - (annualBasic * HraRentThresholdPercent);

        return Math.Max(0, Math.Min(annualHraReceived, Math.Min(rentMinusThreshold, annualBasic * hraPercentOfBasic)));
    }
}
