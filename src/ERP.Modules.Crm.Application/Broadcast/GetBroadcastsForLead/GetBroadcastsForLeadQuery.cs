using ERP.Modules.Crm.Application.Broadcast.GetBroadcastsForContact;
using ERP.Modules.Crm.Domain.Broadcast;
using MediatR;

namespace ERP.Modules.Crm.Application.Broadcast.GetBroadcastsForLead;

public record GetBroadcastsForLeadQuery(Guid LeadId) : IRequest<IReadOnlyList<ContactBroadcastDto>>;

public class GetBroadcastsForLeadQueryHandler : IRequestHandler<GetBroadcastsForLeadQuery, IReadOnlyList<ContactBroadcastDto>>
{
    private readonly IBroadcastRepository _repo;

    public GetBroadcastsForLeadQueryHandler(IBroadcastRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<ContactBroadcastDto>> Handle(GetBroadcastsForLeadQuery request, CancellationToken ct)
    {
        var pairs = await _repo.GetByLeadIdAsync(request.LeadId, ct);
        return pairs.Select(p => new ContactBroadcastDto(
            p.Campaign.Id,
            p.Campaign.Name,
            p.Campaign.TemplateName,
            p.Campaign.Status.ToString(),
            p.Recipient.Status.ToString(),
            p.Recipient.ErrorMessage,
            p.Recipient.SentAt,
            p.Campaign.CreatedAt)).ToList();
    }
}
