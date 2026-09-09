using MediatR;

namespace ERP.Modules.HR.Application.Leave.ApproveLeave;

public record ApproveLeaveCommand(Guid LeaveRequestId) : IRequest;
