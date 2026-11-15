using MediatR;

namespace ERP.Modules.Crm.Application.Broadcast.CreateBroadcast;

public record RecipientInput(string Phone, string ContactName, Guid? ContactId = null);

public record CreateBroadcastCommand(
    string Name,
    string Channel,
    Guid TemplateId,
    string TemplateName,
    IReadOnlyList<RecipientInput> Recipients,
    DateTime? ScheduledAt = null) : IRequest<Guid>;
