using MediatR;

namespace ERP.Modules.HR.Application.Employees.GetEmployee;

public class GetEmployeeQueryHandler : IRequestHandler<GetEmployeeQuery, EmployeeDto?>
{
    private readonly IEmployeeReadService _employeeReadService;

    public GetEmployeeQueryHandler(IEmployeeReadService employeeReadService)
    {
        _employeeReadService = employeeReadService;
    }

    public Task<EmployeeDto?> Handle(GetEmployeeQuery request, CancellationToken cancellationToken)
        => _employeeReadService.GetById(request.EmployeeId, cancellationToken);
}
