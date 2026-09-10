using MediatR;

namespace ERP.Modules.HR.Application.Employees.JobHistory;

public class GetEmployeeJobHistoryQueryHandler : IRequestHandler<GetEmployeeJobHistoryQuery, IReadOnlyList<EmployeeJobHistoryDto>>
{
    private readonly IEmployeeJobHistoryReadService _readService;

    public GetEmployeeJobHistoryQueryHandler(IEmployeeJobHistoryReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<EmployeeJobHistoryDto>> Handle(GetEmployeeJobHistoryQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
