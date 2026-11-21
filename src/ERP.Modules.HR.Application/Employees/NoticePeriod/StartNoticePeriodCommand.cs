using MediatR;

namespace ERP.Modules.HR.Application.Employees.NoticePeriod;

public record StartNoticePeriodCommand(Guid EmployeeId, DateOnly ResignationDate, int NoticePeriodDays) : IRequest;
