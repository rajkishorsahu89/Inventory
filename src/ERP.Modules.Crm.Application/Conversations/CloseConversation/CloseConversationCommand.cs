using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.CloseConversation;

public record CloseConversationCommand(Guid ConversationId) : IRequest;
