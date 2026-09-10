using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetAllLeaveRequests;

public class GetAllLeaveRequestsQueryHandler
    : IRequestHandler<GetAllLeaveRequestsQuery, IReadOnlyList<LeaveRequestDto>>
{
    private readonly ILeaveRequestReadService _leaveRequestReadService;

    public GetAllLeaveRequestsQueryHandler(ILeaveRequestReadService leaveRequestReadService)
    {
        _leaveRequestReadService = leaveRequestReadService;
    }

    public Task<IReadOnlyList<LeaveRequestDto>> Handle(GetAllLeaveRequestsQuery request, CancellationToken cancellationToken)
        => _leaveRequestReadService.GetAll(cancellationToken);
}
