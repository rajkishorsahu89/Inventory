using ERP.Modules.Crm.Domain.Activities;
using MediatR;

namespace ERP.Modules.Crm.Application.Activities.LogActivityForContact;

public record LogActivityForContactCommand(Guid ContactId, ActivityType Type, string Notes, DateTime OccurredAt, string? Subject = null, Guid? AuthorId = null) : IRequest<Guid>;
