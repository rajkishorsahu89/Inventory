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
//   2. Determine the regime from the employee's Verified EmployeeTaxDeclaration for
//      this FY (Old if none exists — today's pre-declaration behavior, unaffected).
//      Under Old regime only: subtract the HRA exemption (least of actual HRA
//      received, rent paid minus 10% of basic, and 50%/40% of basic for a metro/
//      non-metro city) and Section 80C/80D amounts. New regime never applies these
//      — the declaration's figures stay stored for audit but aren't used — and
//      instead gets its own (larger) standard deduction and its own slab table.
//      This is a single branch around WHICH exemptions apply, not a duplicated
//      calculation path — the slab-walking loop itself is regime-agnostic, reading
//      whichever slab set the catalog/repository returns for the resolved regime.
//   3. Take this liability's pro-rata share for the months elapsed so far
//      (including this one) and subtract what's already been withheld this FY
//      (ytdTaxDeducted) -> this month's TDS. Every month re-runs this whole
//      calculation, so a bonus (or any income change) self-corrects the remaining
//      months automatically instead of needing a separate year-end true-up.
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
        var financialYearStartYear = FinancialYear.StartYearFor(payPeriodMonth, payPeriodYear);

        var declaration = await _declarationRepository.GetVerifiedForEmployeeAndFinancialYear(employeeId, financialYearStartYear, cancellationToken);
        var regime = declaration?.Regime ?? TaxRegime.Old;

        var monthsRemainingIncludingThis = FinancialYear.MonthsRemainingInFinancialYear(payPeriodMonth, payPeriodYear);
        var monthsRemainingAfterThis = monthsRemainingIncludingThis - 1;
        var monthsElapsedIncludingThis = 12 - monthsRemainingAfterThis;

        var projectedAnnualIncome = ytdTaxableIncome + taxableMonthlyIncome + (recurringMonthlyTaxableIncome * monthsRemainingAfterThis);

        var standardDeduction = StandardDeductionCatalog.GetFor(financialYearStartYear, regime);
        var exemptionsAndDeductions = regime == TaxRegime.Old
            ? GetHraExemption(declaration, annualBasic, annualHraReceived) + GetSection80Deductions(declaration)
            : 0;
        var taxableAnnualIncome = Math.Max(0, projectedAnnualIncome - standardDeduction - exemptionsAndDeductions);

        var annualTaxWithCess = await GetAnnualTaxWithCess(taxableAnnualIncome, financialYearStartYear, regime, cancellationToken);
        var cumulativeTaxDueByNow = annualTaxWithCess * monthsElapsedIncludingThis / 12;
        var thisMonthTds = Math.Max(0, cumulativeTaxDueByNow - ytdTaxDeducted);

        return new TaxCalculationResult(Math.Round(thisMonthTds, 2));
    }

    public async Task<TaxAnnualBreakupResult> GetAnnualBreakup(
        Guid employeeId,
        int financialYearStartYear,
        decimal annualGrossIncome,
        decimal annualBasic,
        decimal annualHraReceived,
        CancellationToken cancellationToken)
    {
        var declaration = await _declarationRepository.GetVerifiedForEmployeeAndFinancialYear(employeeId, financialYearStartYear, cancellationToken);
        var regime = declaration?.Regime ?? TaxRegime.Old;

        var standardDeduction = StandardDeductionCatalog.GetFor(financialYearStartYear, regime);
        var hraExemption = regime == TaxRegime.Old ? GetHraExemption(declaration, annualBasic, annualHraReceived) : 0;
        var section80CAmount = regime == TaxRegime.Old ? declaration?.Section80CAmount ?? 0 : 0;
        var section80DAmount = regime == TaxRegime.Old ? (declaration?.Section80DSelfAndFamily ?? 0) + (declaration?.Section80DParents ?? 0) : 0;

        var taxableIncome = Math.Max(0, annualGrossIncome - standardDeduction - hraExemption - section80CAmount - section80DAmount);
        var totalTaxLiability = await GetAnnualTaxWithCess(taxableIncome, financialYearStartYear, regime, cancellationToken);

        return new TaxAnnualBreakupResult(
            annualGrossIncome, standardDeduction, hraExemption, section80CAmount, section80DAmount,
            taxableIncome, Math.Round(totalTaxLiability, 2), regime.ToString());
    }

    private async Task<decimal> GetAnnualTaxWithCess(decimal taxableAnnualIncome, int financialYearStartYear, TaxRegime regime, CancellationToken cancellationToken)
    {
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

        return annualTaxBeforeCess * (1 + CessRate);
    }

    private static decimal GetHraExemption(EmployeeTaxDeclaration? declaration, decimal annualBasic, decimal annualHraReceived)
    {
        if (declaration is null)
            return 0;

        var hraPercentOfBasic = declaration.IsMetroCity ? MetroHraPercent : NonMetroHraPercent;
        var rentMinusThreshold = declaration.RentPaidAnnual - (annualBasic * HraRentThresholdPercent);

        return Math.Max(0, Math.Min(annualHraReceived, Math.Min(rentMinusThreshold, annualBasic * hraPercentOfBasic)));
    }

    private static decimal GetSection80Deductions(EmployeeTaxDeclaration? declaration)
        => declaration is null ? 0 : declaration.Section80CAmount + declaration.Section80DSelfAndFamily + declaration.Section80DParents;
}
