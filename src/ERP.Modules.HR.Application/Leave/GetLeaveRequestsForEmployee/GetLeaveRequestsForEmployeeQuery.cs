using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;

public record GetLeaveRequestsForEmployeeQuery(Guid EmployeeId) : IRequest<IReadOnlyList<LeaveRequestDto>>;
