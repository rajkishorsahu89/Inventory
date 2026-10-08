using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.SendMessage;

public record SendMessageCommand(Guid ConversationId, string Body, string AgentName) : IRequest<MessageDto>;
