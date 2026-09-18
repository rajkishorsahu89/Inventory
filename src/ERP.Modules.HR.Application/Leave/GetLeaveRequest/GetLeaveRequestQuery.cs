using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetLeaveRequest;

public record GetLeaveRequestQuery(Guid Id) : IRequest<LeaveRequestDto?>;
