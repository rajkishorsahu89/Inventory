using ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;
using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryStructures.GetAllSalaryStructures;

public record GetAllSalaryStructuresQuery : IRequest<IReadOnlyList<SalaryStructureDto>>;
