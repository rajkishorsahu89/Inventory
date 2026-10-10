namespace ERP.Modules.Crm.Application.Conversations;

public record InboxAnalyticsDto(
    int TotalConversations,
    int OpenConversations,
    int ClosedConversations,
    double ResolutionRate,
    double AvgFirstResponseMinutes,
    IReadOnlyList<ChannelBreakdownDto> ByChannel,
    IReadOnlyList<DailyVolumeDto> DailyTrend,
    IReadOnlyList<HourlyVolumeDto> HourlyHeatmap);

public record ChannelBreakdownDto(string Channel, int Count);
public record DailyVolumeDto(string Date, int Count);
public record HourlyVolumeDto(int Hour, int Count);

public interface IInboxAnalyticsReadService
{
    Task<InboxAnalyticsDto> GetAsync(int days, CancellationToken ct);
}
