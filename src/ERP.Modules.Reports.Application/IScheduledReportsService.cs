namespace ERP.Modules.Reports.Application;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record ScheduledReportDto(
    Guid Id, string Name, string ReportType, string Frequency,
    int? DayOfWeek, int? DayOfMonth, int SendHourUtc,
    string Recipients, bool IsActive, DateTime? LastRunAt, DateTime CreatedAt);

// ── Requests ──────────────────────────────────────────────────────────────────

public record CreateScheduledReportRequest(
    string Name, string ReportType, string Frequency,
    int? DayOfWeek, int? DayOfMonth, int SendHourUtc,
    string Recipients);

public record UpdateScheduledReportRequest(
    string Name, string ReportType, string Frequency,
    int? DayOfWeek, int? DayOfMonth, int SendHourUtc,
    string Recipients);

// ── Interface ─────────────────────────────────────────────────────────────────

public interface IScheduledReportsService
{
    Task<IReadOnlyList<ScheduledReportDto>> GetAll(CancellationToken ct);
    Task<Guid> Create(Guid tenantId, CreateScheduledReportRequest request, CancellationToken ct);
    Task Update(Guid id, UpdateScheduledReportRequest request, CancellationToken ct);
    Task Toggle(Guid id, CancellationToken ct);
    Task Delete(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ScheduledReportDto>> GetDue(DateTime now, CancellationToken ct);
    Task MarkRan(Guid id, DateTime ranAt, CancellationToken ct);
}
