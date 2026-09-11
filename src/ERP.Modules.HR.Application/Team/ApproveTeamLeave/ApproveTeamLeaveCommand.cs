using MediatR;

namespace ERP.Modules.HR.Application.Team.ApproveTeamLeave;

public record ApproveTeamLeaveCommand(Guid LeaveRequestId) : IRequest;
