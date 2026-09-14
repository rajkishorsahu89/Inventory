namespace ERP.Modules.Benefits.Application.EsiCalculation;

// The stable public contract other modules (Payroll) depend on — §2.1's "Payroll
// Engine -> Benefits & Retirement" step, same seam as IPfCalculationService.
// Payroll never touches EmployeeEsiProfile or BenefitsDbContext-equivalent
// persistence directly; it only ever sees this.
public interface IEsiCalculationService
{
    Task<EsiCalculationResult> Calculate(Guid employeeId, decimal grossWage, CancellationToken cancellationToken);
}
