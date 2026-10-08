using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.AssignConversation;

public record AssignConversationCommand(Guid ConversationId, Guid? AgentId, string? AgentName) : IRequest;
