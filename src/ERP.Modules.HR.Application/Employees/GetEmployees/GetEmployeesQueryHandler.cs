using MediatR;

namespace ERP.Modules.HR.Application.Employees.GetEmployees;

public class GetEmployeesQueryHandler : IRequestHandler<GetEmployeesQuery, IReadOnlyList<EmployeeDto>>
{
    private readonly IEmployeeReadService _employeeReadService;

    public GetEmployeesQueryHandler(IEmployeeReadService employeeReadService)
    {
        _employeeReadService = employeeReadService;
    }

    public Task<IReadOnlyList<EmployeeDto>> Handle(GetEmployeesQuery request, CancellationToken cancellationToken)
        => _employeeReadService.GetAll(cancellationToken);
}
