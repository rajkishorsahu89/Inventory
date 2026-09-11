using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Team;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Goals;

public class GetMyGoalsQueryHandler : IRequestHandler<GetMyGoalsQuery, IReadOnlyList<GoalDto>>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IGoalReadService _goalReadService;
    private readonly ICurrentUserContext _currentUserContext;

    public GetMyGoalsQueryHandler(
        IEmployeeReadService employeeReadService, IGoalReadService goalReadService, ICurrentUserContext currentUserContext)
    {
        _employeeReadService = employeeReadService;
        _goalReadService = goalReadService;
        _currentUserContext = currentUserContext;
    }

    public async Task<IReadOnlyList<GoalDto>> Handle(GetMyGoalsQuery request, CancellationToken cancellationToken)
    {
        var me = await CurrentManagerResolver.ResolveAsync(_employeeReadService, _currentUserContext.UserId, cancellationToken);
        return await _goalReadService.GetForEmployee(me.Id, cancellationToken);
    }
}
