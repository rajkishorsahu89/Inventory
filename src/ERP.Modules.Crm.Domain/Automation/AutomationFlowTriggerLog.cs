using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Automation;

public class AutomationFlowTriggerLog : Entity
{
    public Guid FlowId { get; private set; }
    public Guid ConversationId { get; private set; }
    public string TriggerType { get; private set; } = null!;
    public DateTime TriggeredAt { get; private set; }

    private AutomationFlowTriggerLog() { }

    public static AutomationFlowTriggerLog Record(Guid tenantId, Guid flowId, Guid conversationId, string triggerType) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FlowId = flowId,
        ConversationId = conversationId,
        TriggerType = triggerType,
        TriggeredAt = DateTime.UtcNow,
    };
}
