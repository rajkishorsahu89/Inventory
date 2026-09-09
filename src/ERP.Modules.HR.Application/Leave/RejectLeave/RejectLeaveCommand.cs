using MediatR;

namespace ERP.Modules.HR.Application.Leave.RejectLeave;

public record RejectLeaveCommand(Guid LeaveRequestId) : IRequest;
