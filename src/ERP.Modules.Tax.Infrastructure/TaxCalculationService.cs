using ERP.BuildingBlocks.MultiTenancy;
using ERP.BuildingBlocks.Time;
using ERP.Modules.Tax.Application.TaxCalculation;
using ERP.Modules.Tax.Domain.PriorEmployerIncomes;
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
//      this FY — New if none exists yet, per Finance Act 2023 / CBDT Circular
//      04/2023: the New Regime is the statutory default for salaried employees
//      from FY2023-24 onward unless they explicitly opt for the Old Regime via a
//      declaration, so an employee who hasn't (yet, or ever) submitted one must be
//      taxed under New, not Old.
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
//   4. Multi-employer reconciliation: a mid-year joiner's Verified
//      PriorEmployerIncome rows for this employee+FY (income already earned, tax
//      already withheld, at an employer before this one) are folded into the same
//      projection/true-up — combined income determines the tax bracket (Rule 26A),
//      and tax already withheld by the prior employer reduces what this employer
//      still needs to deduct. Only Verified rows count, same trust boundary as the
//      declaration above.
//   5. Surcharge (income above ~50L) with marginal relief: SurchargeCatalog picks
//      the highest bracket the taxable income exceeds, applied to slab tax (not
//      income), then capped so crossing a threshold can never raise total tax by
//      more than the extra income earned — the standard CBDT marginal-relief rule.
//      Cess is charged on (slab tax + surcharge), not slab tax alone.
public class TaxCalculationService : ITaxCalculationService
{
    private const decimal CessRate = 0.04m;
    private const decimal MetroHraPercent = 0.50m;
    private const decimal NonMetroHraPercent = 0.40m;
    private const decimal HraRentThresholdPercent = 0.10m;

    private readonly ITaxSlabRepository _taxSlabRepository;
    private readonly IEmployeeTaxDeclarationRepository _declarationRepository;
    private readonly IPriorEmployerIncomeRepository _priorEmployerIncomeRepository;
    private readonly ITenantContext _tenantContext;

    public TaxCalculationService(
        ITaxSlabRepository taxSlabRepository,
        IEmployeeTaxDeclarationRepository declarationRepository,
        IPriorEmployerIncomeRepository priorEmployerIncomeRepository,
        ITenantContext tenantContext)
    {
        _taxSlabRepository = taxSlabRepository;
        _declarationRepository = declarationRepository;
        _priorEmployerIncomeRepository = priorEmployerIncomeRepository;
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
        CancellationToken cancellationToken,
        decimal annualEmployeePfContribution = 0,
        decimal annualNpsEmployerContribution = 0)
    {
        var financialYearStartYear = FinancialYear.StartYearFor(payPeriodMonth, payPeriodYear);

        var declaration = await _declarationRepository.GetVerifiedForEmployeeAndFinancialYear(employeeId, financialYearStartYear, cancellationToken);
        var regime = declaration?.Regime ?? TaxRegime.New;

        var (priorEmployerIncomeTotal, priorEmployerTaxDeductedTotal) =
            await GetPriorEmployerTotals(employeeId, financialYearStartYear, cancellationToken);

        var monthsRemainingIncludingThis = FinancialYear.MonthsRemainingInFinancialYear(payPeriodMonth, payPeriodYear);
        var monthsRemainingAfterThis = monthsRemainingIncludingThis - 1;
        var monthsElapsedIncludingThis = 12 - monthsRemainingAfterThis;

        var projectedAnnualIncome = ytdTaxableIncome + taxableMonthlyIncome + (recurringMonthlyTaxableIncome * monthsRemainingAfterThis) + priorEmployerIncomeTotal;

        var standardDeduction = StandardDeductionCatalog.GetFor(financialYearStartYear, regime);
        var npsDeduction = declaration?.Section80CCD1BDeduction ?? 0;

        const decimal Section80CCap = 150_000m;
        var declared80C = declaration?.Section80CAmount ?? 0;
        var section80CAmount = regime == TaxRegime.Old
            ? Math.Min(declared80C + annualEmployeePfContribution, Section80CCap)
            : 0;

        // 80CCD(2): employer NPS contribution, capped at 10% of Basic. Deductible under
        // BOTH regimes — one of the few deductions available under the New regime.
        var section80CCD2Amount = Math.Min(annualNpsEmployerContribution, annualBasic * 0.10m);

        var exemptionsAndDeductions = regime == TaxRegime.Old
            ? GetHraExemption(declaration, annualBasic, annualHraReceived) + section80CAmount + GetSection80OtherDeductions(declaration) + section80CCD2Amount
            : npsDeduction + section80CCD2Amount;
        var taxableAnnualIncome = Math.Max(0, projectedAnnualIncome - standardDeduction - exemptionsAndDeductions);

        var breakdown = await GetAnnualTaxBreakdown(taxableAnnualIncome, financialYearStartYear, regime, cancellationToken);
        var cumulativeTaxDueByNow = breakdown.TotalWithCess * monthsElapsedIncludingThis / 12;
        var thisMonthTds = Math.Max(0, cumulativeTaxDueByNow - ytdTaxDeducted - priorEmployerTaxDeductedTotal);

        return new TaxCalculationResult(Math.Round(thisMonthTds, 2));
    }

    public async Task<TaxAnnualBreakupResult> GetAnnualBreakup(
        Guid employeeId,
        int financialYearStartYear,
        decimal annualGrossIncome,
        decimal annualBasic,
        decimal annualHraReceived,
        CancellationToken cancellationToken,
        decimal annualEmployeePfContribution = 0,
        decimal annualNpsEmployerContribution = 0)
    {
        var declaration = await _declarationRepository.GetVerifiedForEmployeeAndFinancialYear(employeeId, financialYearStartYear, cancellationToken);
        var regime = declaration?.Regime ?? TaxRegime.New;

        var (priorEmployerIncomeTotal, priorEmployerTaxDeductedTotal) =
            await GetPriorEmployerTotals(employeeId, financialYearStartYear, cancellationToken);

        var standardDeduction = StandardDeductionCatalog.GetFor(financialYearStartYear, regime);
        var hraExemption = regime == TaxRegime.Old ? GetHraExemption(declaration, annualBasic, annualHraReceived) : 0;

        // Employee EPF contribution is 80C-eligible (Old regime only). Add it to the
        // declared 80C pool before applying the ₹1,50,000 cap so it isn't double-counted
        // if the employee also listed EPF under "Other" in their declaration.
        const decimal Section80CCap = 150_000m;
        var declared80C = declaration?.Section80CAmount ?? 0; // already capped inside the DTO
        var section80CAmount = regime == TaxRegime.Old
            ? Math.Min(declared80C + annualEmployeePfContribution, Section80CCap)
            : 0;

        var section80DAmount = regime == TaxRegime.Old ? (declaration?.Section80DSelfAndFamily ?? 0) + (declaration?.Section80DParents ?? 0) : 0;
        var section24BAmount = regime == TaxRegime.Old ? declaration?.Section24BDeduction ?? 0 : 0;
        var section80CCD1BAmount = declaration?.Section80CCD1BDeduction ?? 0; // both regimes
        var section80EAmount = regime == TaxRegime.Old ? declaration?.EducationLoanInterestAmount ?? 0 : 0;
        var section80GAmount = regime == TaxRegime.Old ? declaration?.Section80GDeduction ?? 0 : 0;
        var section80CCD2Amount = Math.Min(annualNpsEmployerContribution, annualBasic * 0.10m); // both regimes

        var combinedAnnualIncome = annualGrossIncome + priorEmployerIncomeTotal;
        var taxableIncome = Math.Max(0, combinedAnnualIncome - standardDeduction - hraExemption
            - section80CAmount - section80DAmount - section24BAmount
            - section80CCD1BAmount - section80EAmount - section80GAmount - section80CCD2Amount);
        var breakdown = await GetAnnualTaxBreakdown(taxableIncome, financialYearStartYear, regime, cancellationToken);

        return new TaxAnnualBreakupResult(
            annualGrossIncome, standardDeduction, hraExemption, section80CAmount, section80DAmount,
            taxableIncome, Math.Round(breakdown.TotalWithCess, 2), regime.ToString(),
            priorEmployerIncomeTotal, priorEmployerTaxDeductedTotal, Math.Round(breakdown.Surcharge, 2),
            section24BAmount, section80CCD1BAmount, section80EAmount, section80GAmount,
            Math.Round(breakdown.Section87ARebate, 2), section80CCD2Amount);
    }

    private async Task<(decimal IncomeTotal, decimal TaxDeductedTotal)> GetPriorEmployerTotals(
        Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
    {
        var priorEmployerIncomes = await _priorEmployerIncomeRepository.GetVerifiedForEmployeeAndFinancialYear(employeeId, financialYearStartYear, cancellationToken);
        return (priorEmployerIncomes.Sum(p => p.IncomeEarned), priorEmployerIncomes.Sum(p => p.TaxDeducted));
    }

    private async Task<(decimal TaxBeforeSurcharge, decimal Surcharge, decimal Section87ARebate, decimal TotalWithCess)> GetAnnualTaxBreakdown(
        decimal taxableAnnualIncome, int financialYearStartYear, TaxRegime regime, CancellationToken cancellationToken)
    {
        var slabs = await GetSlabs(financialYearStartYear, regime, cancellationToken);
        var taxBeforeSurcharge = WalkSlabs(taxableAnnualIncome, slabs);
        var rebate = Section87ACatalog.GetRebate(taxableAnnualIncome, taxBeforeSurcharge, financialYearStartYear, regime);
        var taxAfterRebate = taxBeforeSurcharge - rebate;
        var surcharge = ComputeSurcharge(taxableAnnualIncome, taxAfterRebate, slabs, financialYearStartYear, regime);
        var totalWithCess = (taxAfterRebate + surcharge) * (1 + CessRate);

        return (taxBeforeSurcharge, surcharge, rebate, totalWithCess);
    }

    private async Task<(decimal Min, decimal? Max, decimal Rate)[]> GetSlabs(int financialYearStartYear, TaxRegime regime, CancellationToken cancellationToken)
    {
        var configured = await _taxSlabRepository.GetForTenant(_tenantContext.TenantId, financialYearStartYear, regime, cancellationToken);
        return configured.Count > 0
            ? configured.OrderBy(s => s.MinIncome).Select(s => (Min: s.MinIncome, Max: s.MaxIncome, s.Rate)).ToArray()
            : DefaultSlabsCatalog.GetFor(financialYearStartYear, regime);
    }

    private static decimal WalkSlabs(decimal taxableAnnualIncome, (decimal Min, decimal? Max, decimal Rate)[] slabs)
    {
        decimal tax = 0;
        foreach (var slab in slabs)
        {
            if (taxableAnnualIncome <= slab.Min)
                continue;

            var slabMax = slab.Max ?? decimal.MaxValue;
            var amountInSlab = Math.Min(taxableAnnualIncome, slabMax) - slab.Min;
            if (amountInSlab > 0)
                tax += amountInSlab * slab.Rate;
        }

        return tax;
    }

    // Marginal relief (CBDT rule): crossing a surcharge threshold can never raise
    // total tax + surcharge by more than the extra income earned crossing it —
    // otherwise a rupee of extra income could leave someone worse off than someone
    // who earned a rupee less. taxAtThreshold uses the PRIOR bracket's rate (0 for
    // the first bracket) since that's what applied just below this threshold.
    private static decimal ComputeSurcharge(
        decimal taxableAnnualIncome, decimal taxBeforeSurcharge, (decimal Min, decimal? Max, decimal Rate)[] slabs,
        int financialYearStartYear, TaxRegime regime)
    {
        var brackets = SurchargeCatalog.GetFor(financialYearStartYear, regime);

        var index = -1;
        for (var i = 0; i < brackets.Length; i++)
        {
            if (taxableAnnualIncome > brackets[i].Threshold)
                index = i;
        }

        if (index == -1)
            return 0;

        var (threshold, rate) = brackets[index];
        var surchargeBeforeRelief = taxBeforeSurcharge * rate;

        var priorRate = index == 0 ? 0m : brackets[index - 1].Rate;
        var taxAtThreshold = WalkSlabs(threshold, slabs);
        var totalAtThreshold = taxAtThreshold * (1 + priorRate);

        var totalBeforeRelief = taxBeforeSurcharge + surchargeBeforeRelief;
        var maxAllowedIncrease = taxableAnnualIncome - threshold;
        var actualIncrease = totalBeforeRelief - totalAtThreshold;
        var relief = Math.Max(0, actualIncrease - maxAllowedIncrease);

        return surchargeBeforeRelief - relief;
    }

    private static decimal GetHraExemption(EmployeeTaxDeclaration? declaration, decimal annualBasic, decimal annualHraReceived)
    {
        if (declaration is null)
            return 0;

        var hraPercentOfBasic = declaration.IsMetroCity ? MetroHraPercent : NonMetroHraPercent;
        var rentMinusThreshold = declaration.RentPaidAnnual - (annualBasic * HraRentThresholdPercent);

        return Math.Max(0, Math.Min(annualHraReceived, Math.Min(rentMinusThreshold, annualBasic * hraPercentOfBasic)));
    }

    // All 80-series deductions EXCEPT 80C — used by Calculate() which now computes
    // 80C separately so employee PF contribution can be folded in before the cap.
    private static decimal GetSection80OtherDeductions(EmployeeTaxDeclaration? declaration)
        => declaration is null ? 0 :
            declaration.Section80DSelfAndFamily + declaration.Section80DParents
            + declaration.Section24BDeduction
            + declaration.Section80CCD1BDeduction
            + declaration.EducationLoanInterestAmount
            + declaration.Section80GDeduction;
}
