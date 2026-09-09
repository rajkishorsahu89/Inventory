using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;

public record GetSalaryStructureQuery(Guid EmployeeId) : IRequest<SalaryStructureDto?>;
