using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.AiCalls;

public class AiCallAgent : Entity
{
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public string Status { get; private set; } = null!;
    public string Direction { get; private set; } = null!;
    public string Goal { get; private set; } = null!;
    public string AgentVoice { get; private set; } = null!;
    public string AgentPersonaName { get; private set; } = null!;
    public string Greeting { get; private set; } = null!;
    public int MaxAttempts { get; private set; }
    public int RetryIntervalHours { get; private set; }
    public string CallWindowStart { get; private set; } = null!;
    public string CallWindowEnd { get; private set; } = null!;
    public int TotalCalls { get; private set; }
    public int ConnectedCalls { get; private set; }
    public int AppointmentsBooked { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private AiCallAgent() { }

    public static AiCallAgent Create(Guid tenantId, string name, string? description,
        string direction, string goal, string agentVoice, string agentPersonaName,
        string greeting, int maxAttempts, int retryIntervalHours,
        string callWindowStart, string callWindowEnd)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Agent name is required.");
        return new AiCallAgent
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            Description = description?.Trim(),
            Status = "Draft",
            Direction = direction,
            Goal = goal,
            AgentVoice = agentVoice,
            AgentPersonaName = agentPersonaName.Trim(),
            Greeting = greeting.Trim(),
            MaxAttempts = maxAttempts,
            RetryIntervalHours = retryIntervalHours,
            CallWindowStart = callWindowStart,
            CallWindowEnd = callWindowEnd,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
    }

    public void Update(string name, string? description, string agentPersonaName, string agentVoice,
        string goal, string greeting, int maxAttempts, int retryIntervalHours,
        string callWindowStart, string callWindowEnd)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Agent name is required.");
        Name = name.Trim();
        Description = description?.Trim();
        AgentPersonaName = agentPersonaName.Trim();
        AgentVoice = agentVoice;
        Goal = goal;
        Greeting = greeting;
        MaxAttempts = maxAttempts;
        RetryIntervalHours = retryIntervalHours;
        CallWindowStart = callWindowStart;
        CallWindowEnd = callWindowEnd;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetStatus(string status)
    {
        Status = status;
        UpdatedAt = DateTime.UtcNow;
    }
}
