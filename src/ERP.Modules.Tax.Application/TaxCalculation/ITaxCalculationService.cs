namespace ERP.Modules.Tax.Application.TaxCalculation;

// §2.1's "Tax Engine" step in the payroll pipeline. The stable public contract
// Payroll depends on — same seam as Benefits' IPfCalculationService.
//
// payPeriodMonth/payPeriodYear are required (not DateTime.Now) so the financial year
// slabs are looked up against is always the run's own period, not "today" — matching
// the rest of the codebase's convention of passing period info in explicitly.
public interface ITaxCalculationService
{
    Task<TaxCalculationResult> Calculate(Guid employeeId, decimal taxableMonthlyIncome, int payPeriodMonth, int payPeriodYear, CancellationToken cancellationToken);
}
