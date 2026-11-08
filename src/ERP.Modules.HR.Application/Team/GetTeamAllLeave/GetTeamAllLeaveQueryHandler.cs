using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.HR.Application.Team;
using MediatR;

namespace ERP.Modules.HR.Application.Team.GetTeamAllLeave;

public class GetTeamAllLeaveQueryHandler : IRequestHandler<GetTeamAllLeaveQuery, IReadOnlyList<LeaveRequestDto>>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly ILeaveRequestReadService _leaveRequestReadService;
    private readonly ICurrentUserContext _currentUserContext;

    public GetTeamAllLeaveQueryHandler(
        IEmployeeReadService employeeReadService,
        ILeaveRequestReadService leaveRequestReadService,
        ICurrentUserContext currentUserContext)
    {
        _employeeReadService = employeeReadService;
        _leaveRequestReadService = leaveRequestReadService;
        _currentUserContext = currentUserContext;
    }

    public async Task<IReadOnlyList<LeaveRequestDto>> Handle(GetTeamAllLeaveQuery request, CancellationToken cancellationToken)
    {
        var me = await CurrentManagerResolver.ResolveAsync(_employeeReadService, _currentUserContext.UserId, cancellationToken);
        var reports = await _employeeReadService.GetByManagerId(me.Id, cancellationToken);
        var reportIds = reports.Select(r => r.Id).Where(id => id != me.Id).ToList();

        return reportIds.Count == 0
            ? []
            : await _leaveRequestReadService.GetForEmployees(reportIds, cancellationToken);
    }
}
