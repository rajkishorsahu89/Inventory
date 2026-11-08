using MediatR;

namespace ERP.Modules.HR.Application.Leave.EncashLeave;

public record EncashLeaveCommand(Guid EmployeeId, string LeaveType, int Days) : IRequest<Guid>;
