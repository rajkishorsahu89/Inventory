using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.MergeConversations;

public record MergeConversationsCommand(Guid SourceId, Guid TargetId, string AgentName) : IRequest;
