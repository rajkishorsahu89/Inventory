using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Team;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews;

public class GetMyReviewsQueryHandler : IRequestHandler<GetMyReviewsQuery, IReadOnlyList<ReviewDto>>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IPerformanceReviewReadService _reviewReadService;
    private readonly ICurrentUserContext _currentUserContext;

    public GetMyReviewsQueryHandler(
        IEmployeeReadService employeeReadService, IPerformanceReviewReadService reviewReadService, ICurrentUserContext currentUserContext)
    {
        _employeeReadService = employeeReadService;
        _reviewReadService = reviewReadService;
        _currentUserContext = currentUserContext;
    }

    public async Task<IReadOnlyList<ReviewDto>> Handle(GetMyReviewsQuery request, CancellationToken cancellationToken)
    {
        var me = await CurrentManagerResolver.ResolveAsync(_employeeReadService, _currentUserContext.UserId, cancellationToken);
        var reviews = await _reviewReadService.GetForEmployee(me.Id, cancellationToken);

        // A Draft review is the manager's private working copy — not yet visible to
        // the employee it's about, same "hasn't happened from their side yet" shape
        // as a leave request that hasn't been decided on.
        return reviews.Where(r => r.Status != "Draft").ToList();
    }
}
