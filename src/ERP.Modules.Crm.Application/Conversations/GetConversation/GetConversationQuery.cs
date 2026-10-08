using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.GetConversation;

public record GetConversationQuery(Guid Id) : IRequest<ConversationDetailDto?>;
