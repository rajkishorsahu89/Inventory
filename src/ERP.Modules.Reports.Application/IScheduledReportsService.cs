namespace ERP.Modules.Reports.Application;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record ScheduledReportDto(
    Guid Id, string Name, string ReportType, string Frequency,
    int? DayOfWeek, int? DayOfMonth, int SendHourUtc,
    string Recipients, string DeliveryChannel, string? Parameters,
    bool IsActive, DateTime? LastRunAt, DateTime CreatedAt);

public record ScheduledReportRunDto(
    Guid Id, DateTime RanAt, string Status, string? ErrorMessage, int RecipientCount);

public record ReportPreviewDto(string Html, string ReportType, string? Parameters);

// ── Requests ──────────────────────────────────────────────────────────────────

public record CreateScheduledReportRequest(
    string Name, string ReportType, string Frequency,
    int? DayOfWeek, int? DayOfMonth, int SendHourUtc,
    string Recipients, string DeliveryChannel = "Email", string? Parameters = null);

public record UpdateScheduledReportRequest(
    string Name, string ReportType, string Frequency,
    int? DayOfWeek, int? DayOfMonth, int SendHourUtc,
    string Recipients, string DeliveryChannel = "Email", string? Parameters = null);

public record PreviewReportRequest(string ReportType, string? Parameters);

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

    // Run history
    Task<IReadOnlyList<ScheduledReportRunDto>> GetRunHistory(Guid reportId, CancellationToken ct);
    Task LogRun(Guid tenantId, Guid reportId, DateTime ranAt, string status, string? errorMessage, int recipientCount, CancellationToken ct);

    // Preview
    ReportPreviewDto Preview(string reportType, string? parameters);
}
