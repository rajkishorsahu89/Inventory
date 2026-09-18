using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetLeaveRequest;

public class GetLeaveRequestQueryHandler : IRequestHandler<GetLeaveRequestQuery, LeaveRequestDto?>
{
    private readonly ILeaveRequestReadService _leaveRequestReadService;

    public GetLeaveRequestQueryHandler(ILeaveRequestReadService leaveRequestReadService)
    {
        _leaveRequestReadService = leaveRequestReadService;
    }

    public Task<LeaveRequestDto?> Handle(GetLeaveRequestQuery request, CancellationToken cancellationToken)
        => _leaveRequestReadService.GetById(request.Id, cancellationToken);
}
