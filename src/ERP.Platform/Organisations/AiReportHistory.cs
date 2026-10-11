namespace ERP.Platform.Organisations;

public class AiReportHistory
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public Guid UserId { get; private set; }
    public string ModuleId { get; private set; } = string.Empty;
    public string? TemplateLabel { get; private set; }
    public string Prompt { get; private set; } = string.Empty;
    public string ReportJson { get; private set; } = string.Empty;
    public DateTimeOffset GeneratedAt { get; private set; }

    private AiReportHistory() { }

    public static AiReportHistory Create(
        Guid organisationId,
        Guid userId,
        string moduleId,
        string? templateLabel,
        string prompt,
        string reportJson)
    {
        return new AiReportHistory
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            UserId = userId,
            ModuleId = moduleId.ToLowerInvariant(),
            TemplateLabel = templateLabel,
            Prompt = prompt,
            ReportJson = reportJson,
            GeneratedAt = DateTimeOffset.UtcNow,
        };
    }
}
