namespace ERP.Modules.Tax.Application.TaxCalculation;

// DELIBERATE PLACEHOLDER — not real Indian income tax law. A flat rate above a
// single monthly threshold, nothing else. Missing, and out of scope for this
// increment: old vs new tax regime choice, progressive slabs, surcharge, health &
// education cess, HRA exemption, standard deduction, Section 80C/80D investment
// declarations, and the TaxDeclaration/InvestmentProof entities §2 HRMS taxonomy
// lists under "Employee Tax." Real Indian TDS calculation is a substantial project
// on its own — this exists only so the Payroll pipeline (§2.1) has a genuine "Tax
// Engine" step to call rather than skipping it, with the exact seam
// (ITaxCalculationService) already in place for a real implementation to replace
// this without touching Payroll at all.
//
// No persistence needed — implemented directly here rather than in an
// Infrastructure project, since there's no Domain entity yet to justify one.
public class SimplifiedTaxCalculationService : ITaxCalculationService
{
    private const decimal MonthlyExemptionThreshold = 25000m;
    private const decimal FlatRate = 0.10m;

    public Task<TaxCalculationResult> Calculate(Guid employeeId, decimal taxableMonthlyIncome, CancellationToken cancellationToken)
    {
        var taxableAboveThreshold = Math.Max(0, taxableMonthlyIncome - MonthlyExemptionThreshold);
        var tax = Math.Round(taxableAboveThreshold * FlatRate, 2);

        return Task.FromResult(new TaxCalculationResult(tax));
    }
}
