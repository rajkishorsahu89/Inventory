using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryArrears;

public record GetSalaryArrearsQuery(Guid EmployeeId, DateOnly EffectiveFrom) : IRequest<SalaryArrearsDto>;
