using MediatR;

namespace ERP.Modules.HR.Application.Employees.OffboardEmployee;

public record OffboardEmployeeCommand(Guid EmployeeId) : IRequest;
