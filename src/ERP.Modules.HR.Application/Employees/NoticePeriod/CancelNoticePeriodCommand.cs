using MediatR;

namespace ERP.Modules.HR.Application.Employees.NoticePeriod;

public record CancelNoticePeriodCommand(Guid EmployeeId) : IRequest;
