using ERP.Modules.Crm.Domain.Broadcast;
using MediatR;

namespace ERP.Modules.Crm.Application.Broadcast.GetBroadcastsForContact;

public record ContactBroadcastDto(
    Guid BroadcastId,
    string Name,
    string TemplateName,
    string Status,
    string RecipientStatus,
    string? ErrorMessage,
    DateTime? SentAt,
    DateTime CreatedAt);

public record GetBroadcastsForContactQuery(Guid ContactId) : IRequest<IReadOnlyList<ContactBroadcastDto>>;

public class GetBroadcastsForContactQueryHandler : IRequestHandler<GetBroadcastsForContactQuery, IReadOnlyList<ContactBroadcastDto>>
{
    private readonly IBroadcastRepository _repo;

    public GetBroadcastsForContactQueryHandler(IBroadcastRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<ContactBroadcastDto>> Handle(GetBroadcastsForContactQuery request, CancellationToken ct)
    {
        var pairs = await _repo.GetByContactIdAsync(request.ContactId, ct);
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
