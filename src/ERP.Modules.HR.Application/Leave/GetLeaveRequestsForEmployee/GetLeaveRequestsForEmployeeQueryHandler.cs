using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;

public class GetLeaveRequestsForEmployeeQueryHandler
    : IRequestHandler<GetLeaveRequestsForEmployeeQuery, IReadOnlyList<LeaveRequestDto>>
{
    private readonly ILeaveRequestReadService _leaveRequestReadService;

    public GetLeaveRequestsForEmployeeQueryHandler(ILeaveRequestReadService leaveRequestReadService)
    {
        _leaveRequestReadService = leaveRequestReadService;
    }

    public Task<IReadOnlyList<LeaveRequestDto>> Handle(GetLeaveRequestsForEmployeeQuery request, CancellationToken cancellationToken)
        => _leaveRequestReadService.GetForEmployee(request.EmployeeId, cancellationToken);
}
