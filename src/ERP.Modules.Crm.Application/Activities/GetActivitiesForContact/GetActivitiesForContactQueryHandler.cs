using ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;
using MediatR;

namespace ERP.Modules.Crm.Application.Activities.GetActivitiesForContact;

public class GetActivitiesForContactQueryHandler : IRequestHandler<GetActivitiesForContactQuery, IReadOnlyList<ActivityDto>>
{
    private readonly IActivityReadService _activityReadService;

    public GetActivitiesForContactQueryHandler(IActivityReadService activityReadService)
    {
        _activityReadService = activityReadService;
    }

    public Task<IReadOnlyList<ActivityDto>> Handle(GetActivitiesForContactQuery request, CancellationToken cancellationToken)
        => _activityReadService.GetForContact(request.ContactId, cancellationToken);
}
