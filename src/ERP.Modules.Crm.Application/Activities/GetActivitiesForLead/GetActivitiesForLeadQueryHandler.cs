using ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;
using MediatR;

namespace ERP.Modules.Crm.Application.Activities.GetActivitiesForLead;

public class GetActivitiesForLeadQueryHandler : IRequestHandler<GetActivitiesForLeadQuery, IReadOnlyList<ActivityDto>>
{
    private readonly IActivityReadService _activityReadService;

    public GetActivitiesForLeadQueryHandler(IActivityReadService activityReadService)
    {
        _activityReadService = activityReadService;
    }

    public Task<IReadOnlyList<ActivityDto>> Handle(GetActivitiesForLeadQuery request, CancellationToken cancellationToken)
        => _activityReadService.GetForLead(request.LeadId, cancellationToken);
}
