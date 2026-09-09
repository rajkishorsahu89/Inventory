using MediatR;

namespace ERP.Modules.HR.Application.Leave.CancelLeave;

public record CancelLeaveCommand(Guid LeaveRequestId) : IRequest;
