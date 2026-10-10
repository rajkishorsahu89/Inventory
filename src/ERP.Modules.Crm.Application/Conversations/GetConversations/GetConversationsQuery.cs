using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.GetConversations;

public record GetConversationsQuery(string? Search = null) : IRequest<IReadOnlyList<ConversationDto>>;
