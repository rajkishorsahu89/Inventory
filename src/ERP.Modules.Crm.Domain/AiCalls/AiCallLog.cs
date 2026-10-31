using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.AiCalls;

public class AiCallLog : Entity
{
    public Guid AgentId { get; private set; }
    public string ContactName { get; private set; } = null!;
    public string ContactPhone { get; private set; } = null!;
    public string Direction { get; private set; } = null!;
    public string Status { get; private set; } = null!;
    public string Outcome { get; private set; } = null!;
    public int DurationSeconds { get; private set; }
    public DateTime StartedAt { get; private set; }
    public string? TranscriptSummary { get; private set; }
    public string? RecordingUrl { get; private set; }

    private AiCallLog() { }

    public static AiCallLog Create(Guid tenantId, Guid agentId, string contactName,
        string contactPhone, string direction, string status, string outcome,
        int durationSeconds, DateTime startedAt, string? transcriptSummary, string? recordingUrl) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        AgentId = agentId,
        ContactName = contactName,
        ContactPhone = contactPhone,
        Direction = direction,
        Status = status,
        Outcome = outcome,
        DurationSeconds = durationSeconds,
        StartedAt = startedAt,
        TranscriptSummary = transcriptSummary,
        RecordingUrl = recordingUrl,
    };
}
