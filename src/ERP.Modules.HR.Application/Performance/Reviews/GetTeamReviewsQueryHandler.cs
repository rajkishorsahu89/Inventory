using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Team;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews;

public class GetTeamReviewsQueryHandler : IRequestHandler<GetTeamReviewsQuery, IReadOnlyList<ReviewDto>>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IPerformanceReviewReadService _reviewReadService;
    private readonly ICurrentUserContext _currentUserContext;

    public GetTeamReviewsQueryHandler(
        IEmployeeReadService employeeReadService, IPerformanceReviewReadService reviewReadService, ICurrentUserContext currentUserContext)
    {
        _employeeReadService = employeeReadService;
        _reviewReadService = reviewReadService;
        _currentUserContext = currentUserContext;
    }

    public async Task<IReadOnlyList<ReviewDto>> Handle(GetTeamReviewsQuery request, CancellationToken cancellationToken)
    {
        var me = await CurrentManagerResolver.ResolveAsync(_employeeReadService, _currentUserContext.UserId, cancellationToken);
        var reports = await _employeeReadService.GetByManagerId(me.Id, cancellationToken);
        var reportIds = reports.Select(r => r.Id).Where(id => id != me.Id).ToList();

        return reportIds.Count == 0 ? [] : await _reviewReadService.GetForEmployees(reportIds, cancellationToken);
    }
}
