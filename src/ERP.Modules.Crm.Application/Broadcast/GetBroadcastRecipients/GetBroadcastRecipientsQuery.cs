using ERP.Modules.Crm.Domain.Broadcast;
using MediatR;

namespace ERP.Modules.Crm.Application.Broadcast.GetBroadcastRecipients;

public record GetBroadcastRecipientsQuery(Guid BroadcastId) : IRequest<IReadOnlyList<BroadcastRecipientDto>>;

public class GetBroadcastRecipientsQueryHandler : IRequestHandler<GetBroadcastRecipientsQuery, IReadOnlyList<BroadcastRecipientDto>>
{
    private readonly IBroadcastRepository _repo;

    public GetBroadcastRecipientsQueryHandler(IBroadcastRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<BroadcastRecipientDto>> Handle(GetBroadcastRecipientsQuery request, CancellationToken ct)
    {
        var recipients = await _repo.GetAllRecipientsAsync(request.BroadcastId, ct);
        return recipients.Select(r => new BroadcastRecipientDto(
            r.Id, r.Phone, r.ContactName, r.Status.ToString(), r.ErrorMessage, r.SentAt,
            r.DeliveredAt, r.ReadAt, r.IsOptedOut)).ToList();
    }
}
