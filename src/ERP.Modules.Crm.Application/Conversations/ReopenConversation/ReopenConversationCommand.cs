using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.ReopenConversation;

public record ReopenConversationCommand(Guid ConversationId) : IRequest;
