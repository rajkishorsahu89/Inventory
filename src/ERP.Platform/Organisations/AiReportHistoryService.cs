using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Organisations;

public class AiReportHistoryService : IAiReportHistoryService
{
    private readonly PlatformDbContext _db;

    public AiReportHistoryService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task Save(Guid organisationId, Guid userId, string moduleId, string? templateLabel, string prompt, string reportJson, CancellationToken cancellationToken)
    {
        var entry = AiReportHistory.Create(organisationId, userId, moduleId, templateLabel, prompt, reportJson);
        _db.AiReportHistory.Add(entry);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AiReportHistoryItemDto>> GetRecent(Guid organisationId, string? moduleId, int limit, CancellationToken cancellationToken)
    {
        var query = _db.AiReportHistory.Where(h => h.OrganisationId == organisationId);

        if (!string.IsNullOrWhiteSpace(moduleId))
            query = query.Where(h => h.ModuleId == moduleId.ToLowerInvariant());

        var rows = await query
            .OrderByDescending(h => h.GeneratedAt)
            .Take(limit)
            .Select(h => new AiReportHistoryItemDto(h.Id, h.ModuleId, h.TemplateLabel, h.Prompt, h.ReportJson, h.GeneratedAt))
            .ToListAsync(cancellationToken);

        return rows;
    }
}
