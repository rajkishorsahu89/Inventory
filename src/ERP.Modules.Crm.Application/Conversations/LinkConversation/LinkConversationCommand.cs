using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.LinkConversation;

public record LinkConversationCommand(
    Guid ConversationId,
    Guid? ContactId,
    Guid? LeadId) : IRequest;
