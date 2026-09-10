using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetAllLeaveRequests;

public record GetAllLeaveRequestsQuery : IRequest<IReadOnlyList<LeaveRequestDto>>;
