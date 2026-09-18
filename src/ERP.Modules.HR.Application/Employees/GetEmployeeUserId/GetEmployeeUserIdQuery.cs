using MediatR;

namespace ERP.Modules.HR.Application.Employees.GetEmployeeUserId;

public record GetEmployeeUserIdQuery(Guid EmployeeId) : IRequest<Guid?>;
