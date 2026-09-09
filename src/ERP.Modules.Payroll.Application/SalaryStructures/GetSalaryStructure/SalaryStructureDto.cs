namespace ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;

public record SalaryStructureDto(
    Guid Id,
    Guid EmployeeId,
    decimal Basic,
    decimal Hra,
    decimal SpecialAllowance,
    decimal Gross,
    DateOnly EffectiveFrom);
