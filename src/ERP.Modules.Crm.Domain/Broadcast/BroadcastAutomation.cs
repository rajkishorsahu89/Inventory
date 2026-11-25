using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Broadcast;

public enum AutomationTriggerEvent { LeadCreated, OpportunityWon, OpportunityLost, ContactCreated }

public class BroadcastAutomation : Entity
{
    public string Name { get; private set; } = null!;
    public string Channel { get; private set; } = "WhatsApp";
    public AutomationTriggerEvent TriggerEvent { get; private set; }
    public Guid TemplateId { get; private set; }
    public string TemplateName { get; private set; } = null!;
    public string? AgentScript { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public int TotalFired { get; private set; }
    public DateTime? LastFiredAt { get; private set; }

    private BroadcastAutomation() { }

    public static BroadcastAutomation Create(Guid tenantId, string name, string channel, AutomationTriggerEvent trigger, Guid templateId, string templateName, string? agentScript) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name,
            Channel = channel,
            TriggerEvent = trigger,
            TemplateId = templateId,
            TemplateName = templateName,
            AgentScript = agentScript,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };

    public void Update(string name, string channel, AutomationTriggerEvent trigger, Guid templateId, string templateName, string? agentScript)
    {
        Name = name;
        Channel = channel;
        TriggerEvent = trigger;
        TemplateId = templateId;
        TemplateName = templateName;
        AgentScript = agentScript;
    }

    public void SetActive(bool active) => IsActive = active;

    public void RecordFired()
    {
        TotalFired++;
        LastFiredAt = DateTime.UtcNow;
    }
}
