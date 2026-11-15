using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.RecordInboundMessage;

public record RecordInboundMessageCommand(
    Channel Channel,
    string ExternalId,
    string SenderName,
    string Body,
    string? AttachmentUrl = null,
    string? AttachmentType = null,
    string? ExternalMessageId = null,
    string? ButtonPayload = null) : IRequest<ConversationDetailDto>;
