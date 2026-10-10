using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.SendMessage;

public record SendMessageCommand(
    Guid ConversationId,
    string Body,
    string AgentName,
    string? AttachmentUrl = null,
    string? AttachmentType = null,
    bool IsNote = false,
    Guid? TemplateId = null) : IRequest<MessageDto>;
