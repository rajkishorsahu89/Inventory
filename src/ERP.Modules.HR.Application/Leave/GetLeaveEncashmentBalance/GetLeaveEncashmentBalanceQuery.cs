using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetLeaveEncashmentBalance;

public record GetLeaveEncashmentBalanceQuery(Guid EmployeeId, int Year)
    : IRequest<IReadOnlyList<LeaveEncashmentBalanceDto>>;
