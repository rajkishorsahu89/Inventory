using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.StartConversation;

public record StartConversationCommand(
    string Channel,
    string ExternalId,
    string ContactName,
    string Body,
    string AgentName) : IRequest<ConversationDetailDto>;
