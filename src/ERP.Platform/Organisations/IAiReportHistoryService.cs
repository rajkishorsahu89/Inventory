namespace ERP.Platform.Organisations;

public record AiReportHistoryItemDto(
    Guid Id,
    string ModuleId,
    string? TemplateLabel,
    string Prompt,
    string ReportJson,
    DateTimeOffset GeneratedAt);

public interface IAiReportHistoryService
{
    Task Save(Guid organisationId, Guid userId, string moduleId, string? templateLabel, string prompt, string reportJson, CancellationToken cancellationToken);
    Task<IReadOnlyList<AiReportHistoryItemDto>> GetRecent(Guid organisationId, string? moduleId, int limit, CancellationToken cancellationToken);
}
