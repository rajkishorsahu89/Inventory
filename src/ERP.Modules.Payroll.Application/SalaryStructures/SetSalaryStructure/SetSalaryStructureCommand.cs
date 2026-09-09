using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryStructures.SetSalaryStructure;

public record SetSalaryStructureCommand(
    Guid EmployeeId,
    decimal Basic,
    decimal Hra,
    decimal SpecialAllowance,
    DateOnly EffectiveFrom) : IRequest<Guid>;
