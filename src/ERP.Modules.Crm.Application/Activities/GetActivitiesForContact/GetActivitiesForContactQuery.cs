using ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;
using MediatR;

namespace ERP.Modules.Crm.Application.Activities.GetActivitiesForContact;

public record GetActivitiesForContactQuery(Guid ContactId) : IRequest<IReadOnlyList<ActivityDto>>;
