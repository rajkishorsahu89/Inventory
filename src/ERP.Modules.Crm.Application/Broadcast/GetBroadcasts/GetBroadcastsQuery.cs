using ERP.Modules.Crm.Domain.Broadcast;
using MediatR;

namespace ERP.Modules.Crm.Application.Broadcast.GetBroadcasts;

public record GetBroadcastsQuery : IRequest<IReadOnlyList<BroadcastDto>>;

public class GetBroadcastsQueryHandler : IRequestHandler<GetBroadcastsQuery, IReadOnlyList<BroadcastDto>>
{
    private readonly IBroadcastRepository _repo;

    public GetBroadcastsQueryHandler(IBroadcastRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<BroadcastDto>> Handle(GetBroadcastsQuery request, CancellationToken ct)
    {
        var list = await _repo.GetAllAsync(ct);
        return list.Select(Map).ToList();
    }

    internal static BroadcastDto Map(Domain.Broadcast.BroadcastCampaign c) => new(
        c.Id, c.Name, c.Channel, c.TemplateId, c.TemplateName,
        c.Status.ToString(), c.CreatedAt, c.ScheduledAt, c.StartedAt, c.CompletedAt,
        c.TotalCount, c.SentCount, c.FailedCount, c.DeliveredCount, c.ReadCount);
}
