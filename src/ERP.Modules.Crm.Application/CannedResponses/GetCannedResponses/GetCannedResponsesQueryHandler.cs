using ERP.Modules.Crm.Domain.CannedResponses;
using MediatR;

namespace ERP.Modules.Crm.Application.CannedResponses.GetCannedResponses;

public class GetCannedResponsesQueryHandler : IRequestHandler<GetCannedResponsesQuery, IReadOnlyList<CannedResponseDto>>
{
    private readonly ICannedResponseRepository _repo;

    public GetCannedResponsesQueryHandler(ICannedResponseRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<CannedResponseDto>> Handle(GetCannedResponsesQuery request, CancellationToken cancellationToken)
    {
        var all = await _repo.GetAllAsync(cancellationToken);
        return all
            .Where(r => request.Channel is null || r.Channel is null || r.Channel == request.Channel)
            .Select(r => new CannedResponseDto(r.Id, r.Title, r.Body, r.Channel))
            .ToList();
    }
}
