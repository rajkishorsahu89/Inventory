using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Team.GetTeamAllLeave;

public record GetTeamAllLeaveQuery : IRequest<IReadOnlyList<LeaveRequestDto>>;
