using MediatR;

namespace ERP.Modules.HR.Application.Employees.ConfirmEmployee;

public record ConfirmEmployeeCommand(Guid EmployeeId) : IRequest;
