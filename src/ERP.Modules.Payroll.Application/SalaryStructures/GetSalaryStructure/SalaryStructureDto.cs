namespace ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;

public record SalaryStructureDto(
    Guid Id,
    Guid EmployeeId,
    decimal Basic,
    decimal Hra,
    decimal SpecialAllowance,
    decimal Gross,
    DateOnly EffectiveFrom,
    decimal LtaAllowance = 0,
    decimal MobileAllowance = 0,
    decimal PetrolAllowance = 0,
    decimal DriverAllowance = 0,
    decimal ProfessionalImprovementAllowance = 0,
    decimal InternetAllowance = 0,
    decimal MealAllowance = 0,
    decimal EmployerPfContribution = 0,
    decimal CostToCompany = 0,
    decimal EmployerPfRatePct = 12,
    decimal NpsEmployerContributionPct = 0)
{
    public decimal NpsEmployerContribution => Math.Round(Basic * (NpsEmployerContributionPct / 100m), 2);
}
