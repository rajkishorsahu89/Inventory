using MediatR;

namespace ERP.Modules.Crm.Application.Broadcast.CreateBroadcast;

public record RecipientInput(string Phone, string ContactName);

public record CreateBroadcastCommand(
    string Name,
    string Channel,
    Guid TemplateId,
    string TemplateName,
    IReadOnlyList<RecipientInput> Recipients) : IRequest<Guid>;
