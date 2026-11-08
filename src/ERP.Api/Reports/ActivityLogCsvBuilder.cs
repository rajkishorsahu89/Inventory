using System.Text;
using ERP.Platform.Audit;

namespace ERP.Api.Reports;

// Same filters as ActivityLogController.GetRecent, just uncapped (well, capped at
// a very high ceiling rather than the UI's "recent 100") so exporting actually
// exports everything matching, not just what the page happened to be showing.
public class ActivityLogCsvBuilder
{
    private const int ExportCap = 100_000;

    private readonly ITenantActivityReadService _activityReadService;

    public ActivityLogCsvBuilder(ITenantActivityReadService activityReadService)
    {
        _activityReadService = activityReadService;
    }

    public async Task<byte[]> Build(
        Guid tenantId, DateOnly? from, DateOnly? to, string? action, Guid? actorUserId, CancellationToken cancellationToken)
    {
        var entries = await _activityReadService.GetRecent(tenantId, ExportCap, 0, from, to, action, actorUserId, cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("Occurred At (UTC),Actor Name,Actor Email,Action,Details");

        foreach (var entry in entries)
        {
            sb.AppendLine(string.Join(",",
                Escape(entry.OccurredAt.ToString("u")), Escape(entry.ActorName), Escape(entry.ActorEmail),
                Escape(entry.Action), Escape(entry.Details)));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string Escape(string? value)
    {
        var text = value ?? "";
        return text.Contains(',') || text.Contains('"')
            ? $"\"{text.Replace("\"", "\"\"")}\""
            : text;
    }
}
