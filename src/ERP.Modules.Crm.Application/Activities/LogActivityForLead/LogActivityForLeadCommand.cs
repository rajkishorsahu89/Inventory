using ERP.Modules.Crm.Domain.Activities;
using MediatR;

namespace ERP.Modules.Crm.Application.Activities.LogActivityForLead;

public record LogActivityForLeadCommand(Guid LeadId, ActivityType Type, string Notes, DateTime OccurredAt, string? Subject = null, Guid? AuthorId = null) : IRequest<Guid>;
