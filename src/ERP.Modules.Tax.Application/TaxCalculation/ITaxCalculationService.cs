namespace ERP.Modules.Tax.Application.TaxCalculation;

// §2.1's "Tax Engine" step in the payroll pipeline. The stable public contract
// Payroll depends on — same seam as Benefits' IPfCalculationService.
public interface ITaxCalculationService
{
    Task<TaxCalculationResult> Calculate(Guid employeeId, decimal taxableMonthlyIncome, CancellationToken cancellationToken);
}
