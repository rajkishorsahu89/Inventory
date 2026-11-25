namespace ERP.Modules.Crm.Application.Broadcast;

public record BroadcastDto(
    Guid Id,
    string Name,
    string Channel,
    Guid TemplateId,
    string TemplateName,
    string Status,
    DateTime CreatedAt,
    DateTime? ScheduledAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    int TotalCount,
    int SentCount,
    int FailedCount,
    int DeliveredCount,
    int ReadCount);

public record BroadcastRecipientDto(
    Guid Id,
    string Phone,
    string ContactName,
    string Status,
    string? ErrorMessage,
    DateTime? SentAt,
    DateTime? DeliveredAt,
    DateTime? ReadAt,
    bool IsOptedOut);

public record BroadcastAutomationDto(
    Guid Id,
    string Name,
    string Channel,
    string TriggerEvent,
    Guid TemplateId,
    string TemplateName,
    string? AgentScript,
    bool IsActive,
    int TotalFired,
    DateTime? LastFiredAt,
    DateTime CreatedAt);
