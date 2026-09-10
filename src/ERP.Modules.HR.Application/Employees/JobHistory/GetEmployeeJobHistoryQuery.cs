using MediatR;

namespace ERP.Modules.HR.Application.Employees.JobHistory;

public record GetEmployeeJobHistoryQuery(Guid EmployeeId) : IRequest<IReadOnlyList<EmployeeJobHistoryDto>>;
