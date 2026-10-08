using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.GetConversations;

public record GetConversationsQuery : IRequest<IReadOnlyList<ConversationDto>>;
