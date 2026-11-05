using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryStructures.SetSalaryStructure;

public record SetSalaryStructureCommand(
    Guid EmployeeId,
    decimal Basic,
    decimal Hra,
    decimal SpecialAllowance,
    DateOnly EffectiveFrom,
    decimal LtaAllowance = 0,
    decimal MobileAllowance = 0,
    decimal PetrolAllowance = 0,
    decimal DriverAllowance = 0,
    decimal ProfessionalImprovementAllowance = 0,
    decimal InternetAllowance = 0,
    decimal MealAllowance = 0,
    decimal EmployerPfRatePct = 12,
    decimal NpsEmployerContributionPct = 0) : IRequest<Guid>;
