using MediatR;

namespace ERP.Modules.HR.Application.Employees.GetEmployeeUserId;

public class GetEmployeeUserIdQueryHandler : IRequestHandler<GetEmployeeUserIdQuery, Guid?>
{
    private readonly IEmployeeReadService _employeeReadService;

    public GetEmployeeUserIdQueryHandler(IEmployeeReadService employeeReadService)
    {
        _employeeReadService = employeeReadService;
    }

    public Task<Guid?> Handle(GetEmployeeUserIdQuery request, CancellationToken cancellationToken)
        => _employeeReadService.GetUserId(request.EmployeeId, cancellationToken);
}
