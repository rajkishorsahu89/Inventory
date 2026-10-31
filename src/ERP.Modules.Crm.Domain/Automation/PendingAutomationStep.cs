using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Automation;

public class PendingAutomationStep : Entity
{
    public Guid FlowId { get; private set; }
    public Guid ConversationId { get; private set; }
    public string ExternalId { get; private set; } = null!;
    public string Channel { get; private set; } = null!;
    public int StepOrder { get; private set; }
    public string ActionType { get; private set; } = null!;
    public string? TemplateId { get; private set; }
    public string? MessageBody { get; private set; }
    public string? AgentId { get; private set; }
    public string? AgentName { get; private set; }
    public string? LabelId { get; private set; }
    public string? LabelName { get; private set; }
    public string? StageId { get; private set; }
    public string? TaskTitle { get; private set; }
    public DateTime DueAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public bool Cancelled { get; private set; }

    private PendingAutomationStep() { }

    public static PendingAutomationStep Schedule(
        Guid tenantId, Guid flowId, Guid conversationId, string externalId, string channel,
        int stepOrder, string actionType, string? templateId, string? messageBody,
        string? agentId, string? agentName, string? labelId, string? labelName,
        string? stageId, string? taskTitle, DateTime dueAt) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FlowId = flowId,
        ConversationId = conversationId,
        ExternalId = externalId,
        Channel = channel,
        StepOrder = stepOrder,
        ActionType = actionType,
        TemplateId = templateId,
        MessageBody = messageBody,
        AgentId = agentId,
        AgentName = agentName,
        LabelId = labelId,
        LabelName = labelName,
        StageId = stageId,
        TaskTitle = taskTitle,
        DueAt = dueAt,
    };

    public void MarkProcessed() => ProcessedAt = DateTime.UtcNow;
    public void Cancel() => Cancelled = true;
}
