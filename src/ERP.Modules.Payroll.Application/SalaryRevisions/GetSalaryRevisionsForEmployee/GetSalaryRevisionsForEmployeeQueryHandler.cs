using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.GetSalaryRevisionsForEmployee;

public class GetSalaryRevisionsForEmployeeQueryHandler : IRequestHandler<GetSalaryRevisionsForEmployeeQuery, IReadOnlyList<SalaryRevisionRequestDto>>
{
    private readonly ISalaryRevisionRequestReadService _readService;

    public GetSalaryRevisionsForEmployeeQueryHandler(ISalaryRevisionRequestReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<SalaryRevisionRequestDto>> Handle(GetSalaryRevisionsForEmployeeQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
