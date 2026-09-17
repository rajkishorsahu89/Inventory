namespace ERP.Modules.Tax.Application.ProfessionalTaxCalculation;

// The stable public contract Payroll depends on — same seam as
// IEsiCalculationService/ITaxCalculationService. State and grossWage are passed in
// by the caller rather than looked up here — Tax's calculation services don't
// reach into HR's Employee entity, the same reasoning EsiCalculationService takes
// grossWage directly instead of fetching a salary structure itself.
public interface IProfessionalTaxCalculationService
{
    Task<ProfessionalTaxResult> Calculate(Guid employeeId, string? state, decimal grossWage, CancellationToken cancellationToken);
}
