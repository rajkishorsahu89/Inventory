namespace ERP.Modules.Benefits.Application.PfCalculation;

public record PfCalculationResult(
    decimal PfWage,
    decimal EmployeeContribution,
    decimal EmployerContribution,
    decimal PensionContribution,
    decimal EdliContribution);
