using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetLeaveBalance;

public record GetLeaveBalanceQuery(Guid EmployeeId, int Year) : IRequest<IReadOnlyList<LeaveBalanceDto>>;
