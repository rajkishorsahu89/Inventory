using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.BulkUpdateConversations;

/// <summary>Action: "Close" | "Reopen" | "Pending" | "Assign" | "Unassign"</summary>
public record BulkUpdateConversationsCommand(
    IReadOnlyList<Guid> ConversationIds,
    string Action,
    Guid? AgentId = null,
    string? AgentName = null) : IRequest<int>;
