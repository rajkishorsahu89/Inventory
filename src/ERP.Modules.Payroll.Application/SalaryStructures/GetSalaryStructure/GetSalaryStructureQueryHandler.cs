using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;

public class GetSalaryStructureQueryHandler : IRequestHandler<GetSalaryStructureQuery, SalaryStructureDto?>
{
    private readonly ISalaryStructureReadService _readService;

    public GetSalaryStructureQueryHandler(ISalaryStructureReadService readService)
    {
        _readService = readService;
    }

    public Task<SalaryStructureDto?> Handle(GetSalaryStructureQuery request, CancellationToken cancellationToken)
        => _readService.GetByEmployeeId(request.EmployeeId, cancellationToken);
}
