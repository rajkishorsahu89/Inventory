using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Broadcast;
using MediatR;

namespace ERP.Modules.Crm.Application.Broadcast.GetBroadcastById;

public record GetBroadcastByIdQuery(Guid Id) : IRequest<BroadcastDto>;

public class GetBroadcastByIdQueryHandler : IRequestHandler<GetBroadcastByIdQuery, BroadcastDto>
{
    private readonly IBroadcastRepository _repo;

    public GetBroadcastByIdQueryHandler(IBroadcastRepository repo) => _repo = repo;

    public async Task<BroadcastDto> Handle(GetBroadcastByIdQuery request, CancellationToken ct)
    {
        var c = await _repo.GetByIdAsync(request.Id, ct)
            ?? throw new DomainException("Campaign not found.");
        return GetBroadcasts.GetBroadcastsQueryHandler.Map(c);
    }
}
