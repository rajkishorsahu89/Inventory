using MediatR;

namespace ERP.Modules.HR.Application.Employees.GetEmployees;

public record GetEmployeesQuery : IRequest<IReadOnlyList<EmployeeDto>>;
