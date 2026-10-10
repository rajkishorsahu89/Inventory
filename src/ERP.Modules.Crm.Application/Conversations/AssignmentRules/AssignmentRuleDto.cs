namespace ERP.Modules.Crm.Application.Conversations.AssignmentRules;

public record AssignmentRuleAgentDto(Guid AgentId, string AgentName);

public record AssignmentRuleDto(
    Guid Id,
    string? Channel,
    string Strategy,
    int Priority,
    bool IsActive,
    Guid? DirectAgentId,
    string? DirectAgentName,
    IReadOnlyList<AssignmentRuleAgentDto> AgentPool);
