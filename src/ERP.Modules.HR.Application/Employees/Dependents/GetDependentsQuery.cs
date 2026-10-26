using MediatR;

namespace ERP.Modules.HR.Application.Employees.Dependents;

public record GetDependentsQuery(Guid EmployeeId) : IRequest<IReadOnlyList<EmployeeDependentDto>>;
