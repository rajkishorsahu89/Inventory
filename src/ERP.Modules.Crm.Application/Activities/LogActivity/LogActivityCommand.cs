using ERP.Modules.Crm.Domain.Activities;
using MediatR;

namespace ERP.Modules.Crm.Application.Activities.LogActivity;

public record LogActivityCommand(Guid OpportunityId, ActivityType Type, string Notes, DateTime OccurredAt, Guid? AuthorId = null) : IRequest<Guid>;
