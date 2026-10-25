namespace ERP.Modules.HR.Application.Activity;

public record HeartbeatRequest(bool IsActive, string? PageRoute, string? AppName, string? WindowTitle);

// ActivityWatch AFK event — status is "not-afk" (active) or "afk" (idle)
public record AwEvent(DateTimeOffset Timestamp, double Duration, AwEventData Data);
public record AwEventData(string Status);
public record AwSyncRequest(AwEvent[] Events);

public record EmployeeActivityDto(
    Guid EmployeeId,
    string EmployeeName,
    string? PhotoUrl,
    string? Department,
    string? Designation,
    // live status
    bool IsOnline,
    bool IsActive,
    string? CurrentPage,
    string? AppName,
    string? WindowTitle,
    DateTime? LastSeenAt,
    // today totals
    int ActiveSecondsToday,
    int IdleSecondsToday
);

public record AppActivityDto(string AppName, int ActiveSeconds);

public record ActivitySummaryDto(
    Guid EmployeeId,
    string EmployeeName,
    DateTime Date,
    int ActiveSeconds,
    int IdleSeconds,
    DateTime? LastSeenAt
);

public record DayDetailDto(string Date, int ActiveSeconds, int IdleSeconds, IReadOnlyList<AppActivityDto> Apps);

public record EmployeeDetailDto(
    Guid EmployeeId,
    string EmployeeName,
    string? Designation,
    string? Department,
    string? PhotoUrl,
    bool IsOnline,
    bool IsActive,
    DateTime? LastSeenAt,
    string? CurrentPage,
    string? AppName,
    string? WindowTitle,
    int ActiveSecondsToday,
    int IdleSecondsToday,
    IReadOnlyList<ActivitySummaryDto> Records,
    IReadOnlyList<AppActivityDto> AppActivitiesToday
);

public interface IActivityService
{
    // Called by the Angular heartbeat — upserts today's summary row
    Task RecordHeartbeatAsync(Guid tenantId, Guid employeeId, bool isActive, string? pageRoute, string? appName, string? windowTitle, CancellationToken ct);

    // Admin dashboard — all employees, live status + today totals
    Task<IReadOnlyList<EmployeeActivityDto>> GetLiveDashboardAsync(Guid tenantId, CancellationToken ct);

    // Employee self-view — own summary rows, last 30 days
    Task<IReadOnlyList<ActivitySummaryDto>> GetMyActivityAsync(Guid tenantId, Guid employeeId, CancellationToken ct);

    // Employee self-view — per-app active time today
    Task<IReadOnlyList<AppActivityDto>> GetMyAppActivitiesAsync(Guid tenantId, Guid employeeId, CancellationToken ct);

    // Resolve the employee record linked to a platform UserId
    Task<Guid?> ResolveEmployeeByUserIdAsync(Guid tenantId, Guid userId, CancellationToken ct);

    // Admin detail — one employee live status + 30-day history
    Task<EmployeeDetailDto?> GetEmployeeDetailAsync(Guid tenantId, Guid employeeId, CancellationToken ct);

    // Employee self-view — per-app active time for a specific day
    Task<DayDetailDto> GetMyDayDetailAsync(Guid tenantId, Guid employeeId, DateTime date, CancellationToken ct);

    // Bulk-import ActivityWatch AFK events — merges into EmployeeActivitySummary by day
    Task BulkSyncAwEventsAsync(Guid tenantId, Guid employeeId, AwEvent[] events, CancellationToken ct);
}
