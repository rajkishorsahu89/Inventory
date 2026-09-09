using MediatR;

namespace ERP.Modules.HR.Application.Employees.LinkEmployeeUser;

public record LinkEmployeeUserCommand(Guid EmployeeId, Guid UserId) : IRequest;
