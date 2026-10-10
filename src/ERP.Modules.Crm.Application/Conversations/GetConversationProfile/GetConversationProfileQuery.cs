using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.GetConversationProfile;

public record GetConversationProfileQuery(Guid ConversationId) : IRequest<ConversationProfileDto?>;
