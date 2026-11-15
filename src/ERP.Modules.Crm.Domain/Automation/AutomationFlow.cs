using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Automation;

public class AutomationFlow : Entity
{
    public string Channel { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public string Status { get; private set; } = null!;
    public string TriggerType { get; private set; } = null!;
    public string? TriggerKeyword { get; private set; }
    public int? TriggerNoReplyHours { get; private set; }
    public string? TriggerButtonPayload { get; private set; }
    public bool StopOnReply { get; private set; }
    public int TotalRuns { get; private set; }
    public DateTime? LastTriggeredAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private readonly List<AutomationStep> _steps = new();
    public IReadOnlyList<AutomationStep> Steps => _steps.AsReadOnly();

    private AutomationFlow() { }

    public static AutomationFlow Create(
        Guid tenantId, string channel, string name, string? description,
        string triggerType, string? triggerKeyword, int? triggerNoReplyHours,
        bool stopOnReply, string? triggerButtonPayload = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Flow name is required.");
        return new AutomationFlow
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Channel = channel,
            Name = name.Trim(),
            Description = description?.Trim(),
            Status = "Draft",
            TriggerType = triggerType,
            TriggerKeyword = triggerKeyword?.Trim(),
            TriggerNoReplyHours = triggerNoReplyHours,
            TriggerButtonPayload = triggerButtonPayload?.Trim(),
            StopOnReply = stopOnReply,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
    }

    public void Update(string name, string? description,
        string triggerType, string? triggerKeyword, int? triggerNoReplyHours,
        bool stopOnReply, IReadOnlyList<AutomationStep> steps, string? triggerButtonPayload = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Flow name is required.");
        Name = name.Trim();
        Description = description?.Trim();
        TriggerType = triggerType;
        TriggerKeyword = triggerKeyword?.Trim();
        TriggerNoReplyHours = triggerNoReplyHours;
        TriggerButtonPayload = triggerButtonPayload?.Trim();
        StopOnReply = stopOnReply;
        _steps.Clear();
        _steps.AddRange(steps);
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetStatus(string status)
    {
        Status = status;
        UpdatedAt = DateTime.UtcNow;
    }

    public void RecordRun()
    {
        TotalRuns++;
        LastTriggeredAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }
}
