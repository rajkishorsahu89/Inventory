namespace ERP.Modules.Benefits.Application.EsiCalculation;

public record EsiCalculationResult(
    decimal EsiWage,
    decimal EmployeeContribution,
    decimal EmployerContribution);
