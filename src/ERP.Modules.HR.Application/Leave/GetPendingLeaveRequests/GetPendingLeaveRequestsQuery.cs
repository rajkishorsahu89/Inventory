using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetPendingLeaveRequests;

public record GetPendingLeaveRequestsQuery : IRequest<IReadOnlyList<LeaveRequestDto>>;
