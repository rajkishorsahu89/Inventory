using MediatR;

namespace ERP.Modules.HR.Application.Team.RejectTeamLeave;

public record RejectTeamLeaveCommand(Guid LeaveRequestId) : IRequest;
