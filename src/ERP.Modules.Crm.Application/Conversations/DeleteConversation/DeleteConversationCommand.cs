using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.DeleteConversation;

public record DeleteConversationCommand(Guid ConversationId) : IRequest;
