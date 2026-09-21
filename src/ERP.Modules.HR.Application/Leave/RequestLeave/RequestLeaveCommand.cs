using MediatR;

namespace ERP.Modules.HR.Application.Leave.RequestLeave;

public record RequestLeaveCommand(
    Guid EmployeeId,
    string LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    string Reason) : IRequest<Guid>;
