using ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;
using MediatR;

namespace ERP.Modules.Crm.Application.Activities.GetActivitiesForLead;

public record GetActivitiesForLeadQuery(Guid LeadId) : IRequest<IReadOnlyList<ActivityDto>>;
