using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Team.GetTeamPendingLeave;

public record GetTeamPendingLeaveQuery : IRequest<IReadOnlyList<LeaveRequestDto>>;
