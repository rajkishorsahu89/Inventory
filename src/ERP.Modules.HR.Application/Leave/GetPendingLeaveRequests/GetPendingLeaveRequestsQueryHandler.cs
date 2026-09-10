using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetPendingLeaveRequests;

public class GetPendingLeaveRequestsQueryHandler
    : IRequestHandler<GetPendingLeaveRequestsQuery, IReadOnlyList<LeaveRequestDto>>
{
    private readonly ILeaveRequestReadService _leaveRequestReadService;

    public GetPendingLeaveRequestsQueryHandler(ILeaveRequestReadService leaveRequestReadService)
    {
        _leaveRequestReadService = leaveRequestReadService;
    }

    public Task<IReadOnlyList<LeaveRequestDto>> Handle(GetPendingLeaveRequestsQuery request, CancellationToken cancellationToken)
        => _leaveRequestReadService.GetPending(cancellationToken);
}
