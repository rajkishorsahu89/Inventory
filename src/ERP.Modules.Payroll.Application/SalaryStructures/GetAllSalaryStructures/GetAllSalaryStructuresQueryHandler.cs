using ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;
using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryStructures.GetAllSalaryStructures;

public class GetAllSalaryStructuresQueryHandler
    : IRequestHandler<GetAllSalaryStructuresQuery, IReadOnlyList<SalaryStructureDto>>
{
    private readonly ISalaryStructureReadService _salaryStructureReadService;

    public GetAllSalaryStructuresQueryHandler(ISalaryStructureReadService salaryStructureReadService)
    {
        _salaryStructureReadService = salaryStructureReadService;
    }

    public Task<IReadOnlyList<SalaryStructureDto>> Handle(GetAllSalaryStructuresQuery request, CancellationToken cancellationToken)
        => _salaryStructureReadService.GetAll(cancellationToken);
}
