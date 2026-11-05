namespace ERP.Modules.Benefits.Application.PfCalculation;

// The stable public contract other modules (Payroll) depend on — §2.1's "Payroll
// Engine -> Benefits & Retirement" step. Payroll never touches EmployeePfProfile or
// PlatformDbContext-equivalent persistence directly; it only ever sees this.
public interface IPfCalculationService
{
    Task<PfCalculationResult> Calculate(Guid employeeId, decimal basicWage, CancellationToken cancellationToken, decimal pfRatePct = 12m);
}
