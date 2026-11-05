namespace ERP.Modules.Tax.Application.TaxCalculation;

// §2.1's "Tax Engine" step in the payroll pipeline. The stable public contract
// Payroll depends on — same seam as Benefits' IPfCalculationService.
//
// All period/YTD info is passed in explicitly (never DateTime.Now, never looked up
// by this service itself) so a payroll run's tax is always computed against its own
// period and its own prior-runs history, not "today":
//   - taxableMonthlyIncome: this month's ACTUAL taxable income, including any
//     one-off amount like a bonus.
//   - recurringMonthlyTaxableIncome: the baseline used to PROJECT the remaining
//     months of the financial year — excludes one-off amounts, so a bonus this
//     month isn't wrongly assumed to repeat every remaining month.
//   - ytdTaxableIncome / ytdTaxDeducted: sums from this employee's own Completed
//     payroll runs earlier in the same financial year (0 for the first run of the
//     year), used to true up this month's withholding against the year so far.
//   - annualBasic / annualHraReceived: the employee's Basic/HRA salary components,
//     annualized (x12), used only for HRA exemption — 0 if the caller has no
//     salary structure figures to offer (exemption then correctly resolves to 0).
public interface ITaxCalculationService
{
    Task<TaxCalculationResult> Calculate(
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
        decimal annualNpsEmployerContribution = 0);

    // Form 16's annual breakup for a FINISHED financial year — no projection, no
    // YTD true-up (the year is already known), just the same exemption/deduction
    // rules Calculate applies monthly, run once over the year's actual totals.
    // annualEmployeePfContribution: employee's own EPF deduction for the year —
    // eligible under Section 80C (Old regime only), folded into the 80C pool before
    // the ₹1,50,000 cap is applied. Pass 0 when no PF profile exists.
    Task<TaxAnnualBreakupResult> GetAnnualBreakup(
        Guid employeeId,
        int financialYearStartYear,
        decimal annualGrossIncome,
        decimal annualBasic,
        decimal annualHraReceived,
        CancellationToken cancellationToken,
        decimal annualEmployeePfContribution = 0,
        decimal annualNpsEmployerContribution = 0);
}
