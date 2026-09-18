using MediatR;

namespace ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;

public class GetActivitiesForOpportunityQueryHandler : IRequestHandler<GetActivitiesForOpportunityQuery, IReadOnlyList<ActivityDto>>
{
    private readonly IActivityReadService _activityReadService;

    public GetActivitiesForOpportunityQueryHandler(IActivityReadService activityReadService)
    {
        _activityReadService = activityReadService;
    }

    public Task<IReadOnlyList<ActivityDto>> Handle(GetActivitiesForOpportunityQuery request, CancellationToken cancellationToken)
        => _activityReadService.GetForOpportunity(request.OpportunityId, cancellationToken);
}
