using ERP.Modules.Crm.Application.Conversations;
using ERP.Modules.Crm.Domain.Conversations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class InboxAnalyticsReadService : IInboxAnalyticsReadService
{
    private readonly CrmDbContext _db;

    public InboxAnalyticsReadService(CrmDbContext db) => _db = db;

    public async Task<InboxAnalyticsDto> GetAsync(int days, CancellationToken ct)
    {
        var since = DateTime.UtcNow.AddDays(-days);

        var conversations = await _db.Conversations
            .Include(c => c.Messages)
            .Where(c => c.CreatedAt >= since)
            .ToListAsync(ct);

        var total = conversations.Count;
        var open = conversations.Count(c => c.Status != ConversationStatus.Closed);
        var closed = conversations.Count(c => c.Status == ConversationStatus.Closed);
        var resolutionRate = total > 0 ? Math.Round((double)closed / total * 100, 1) : 0;

        // Per-channel breakdown
        var byChannel = conversations
            .GroupBy(c => c.Channel.ToString())
            .Select(g => new ChannelBreakdownDto(g.Key, g.Count()))
            .OrderByDescending(x => x.Count)
            .ToList();

        // Daily trend
        var dailyTrend = Enumerable.Range(0, days)
            .Select(i => DateTime.UtcNow.AddDays(-days + 1 + i).Date)
            .Select(date => new DailyVolumeDto(
                date.ToString("MMM d"),
                conversations.Count(c => c.CreatedAt.Date == date)))
            .ToList();

        // Hourly heatmap (all inbound messages)
        var allInbound = conversations
            .SelectMany(c => c.Messages.Where(m => m.Direction == MessageDirection.Inbound))
            .ToList();

        var hourlyMap = allInbound
            .GroupBy(m => m.SentAt.Hour)
            .ToDictionary(g => g.Key, g => g.Count());

        var hourlyHeatmap = Enumerable.Range(0, 24)
            .Select(h => new HourlyVolumeDto(h, hourlyMap.GetValueOrDefault(h, 0)))
            .ToList();

        // Average first response time
        var responseTimes = new List<double>();
        foreach (var conv in conversations)
        {
            var firstInbound = conv.Messages
                .Where(m => m.Direction == MessageDirection.Inbound)
                .MinBy(m => m.SentAt);
            if (firstInbound is null) continue;

            var firstReply = conv.Messages
                .Where(m => m.Direction == MessageDirection.Outbound && !m.IsNote && m.SentAt > firstInbound.SentAt)
                .MinBy(m => m.SentAt);
            if (firstReply is null) continue;

            responseTimes.Add((firstReply.SentAt - firstInbound.SentAt).TotalMinutes);
        }

        var avgFirstResponse = responseTimes.Count > 0
            ? Math.Round(responseTimes.Average(), 1)
            : 0;

        return new InboxAnalyticsDto(
            total, open, closed, resolutionRate, avgFirstResponse,
            byChannel, dailyTrend, hourlyHeatmap);
    }
}
