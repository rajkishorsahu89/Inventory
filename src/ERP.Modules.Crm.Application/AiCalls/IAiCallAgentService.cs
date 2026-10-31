namespace ERP.Modules.Crm.Application.AiCalls;

public record AiCallAgentDto(
    Guid Id, string Name, string? Description, string Status,
    string Direction, string Goal, string AgentVoice, string AgentPersonaName,
    string Greeting, int MaxAttempts, int RetryIntervalHours,
    string CallWindowStart, string CallWindowEnd,
    int TotalCalls, int ConnectedCalls, int AppointmentsBooked,
    DateTime CreatedAt, DateTime UpdatedAt);

public record AiCallLogDto(
    Guid Id, Guid AgentId, string ContactName, string ContactPhone,
    string Direction, string Status, string Outcome,
    int DurationSeconds, DateTime StartedAt, string? TranscriptSummary, string? RecordingUrl);

public record CreateAiCallAgentRequest(
    string Name, string? Description, string Direction, string Goal,
    string AgentVoice, string AgentPersonaName, string Greeting,
    int MaxAttempts, int RetryIntervalHours, string CallWindowStart, string CallWindowEnd);

public record UpdateAiCallAgentRequest(
    string Name, string? Description, string AgentPersonaName, string AgentVoice,
    string Goal, string Greeting, int MaxAttempts, int RetryIntervalHours,
    string CallWindowStart, string CallWindowEnd);

public record SetAgentStatusRequest(string Status);

public interface IAiCallAgentService
{
    Task<IReadOnlyList<AiCallAgentDto>> GetAll(CancellationToken ct);
    Task<AiCallAgentDto?> GetById(Guid id, CancellationToken ct);
    Task<Guid> Create(Guid tenantId, CreateAiCallAgentRequest request, CancellationToken ct);
    Task Update(Guid id, UpdateAiCallAgentRequest request, CancellationToken ct);
    Task SetStatus(Guid id, string status, CancellationToken ct);
    Task Delete(Guid id, CancellationToken ct);
    Task<IReadOnlyList<AiCallLogDto>> GetLogs(Guid agentId, CancellationToken ct);
}
