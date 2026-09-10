using MediatR;

namespace ERP.Modules.HR.Application.Employees.GetEmployee;

public record GetEmployeeQuery(Guid EmployeeId) : IRequest<EmployeeDto?>;
