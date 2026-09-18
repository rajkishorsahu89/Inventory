using MediatR;

namespace ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;

public record GetActivitiesForOpportunityQuery(Guid OpportunityId) : IRequest<IReadOnlyList<ActivityDto>>;
