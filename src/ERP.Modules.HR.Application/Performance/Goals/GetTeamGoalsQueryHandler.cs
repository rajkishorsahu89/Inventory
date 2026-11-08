using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Team;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Goals;

public class GetTeamGoalsQueryHandler : IRequestHandler<GetTeamGoalsQuery, IReadOnlyList<GoalDto>>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IGoalReadService _goalReadService;
    private readonly ICurrentUserContext _currentUserContext;

    public GetTeamGoalsQueryHandler(
        IEmployeeReadService employeeReadService, IGoalReadService goalReadService, ICurrentUserContext currentUserContext)
    {
        _employeeReadService = employeeReadService;
        _goalReadService = goalReadService;
        _currentUserContext = currentUserContext;
    }

    public async Task<IReadOnlyList<GoalDto>> Handle(GetTeamGoalsQuery request, CancellationToken cancellationToken)
    {
        var me = await CurrentManagerResolver.ResolveAsync(_employeeReadService, _currentUserContext.UserId, cancellationToken);
        var reports = await _employeeReadService.GetByManagerId(me.Id, cancellationToken);
        var reportIds = reports.Select(r => r.Id).Where(id => id != me.Id).ToList();

        return reportIds.Count == 0 ? [] : await _goalReadService.GetForEmployees(reportIds, cancellationToken);
    }
}
