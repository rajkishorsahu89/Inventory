using ERP.Modules.Crm.Domain.AudienceSegments;
using MediatR;

namespace ERP.Modules.Crm.Application.AudienceSegments.GetSegments;

public record GetSegmentsQuery : IRequest<IReadOnlyList<AudienceSegmentDto>>;

public class GetSegmentsQueryHandler : IRequestHandler<GetSegmentsQuery, IReadOnlyList<AudienceSegmentDto>>
{
    private readonly IAudienceSegmentRepository _repo;

    public GetSegmentsQueryHandler(IAudienceSegmentRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<AudienceSegmentDto>> Handle(GetSegmentsQuery request, CancellationToken ct)
    {
        var segments = await _repo.GetAllAsync(ct);
        return segments.Select(s => new AudienceSegmentDto(s.Id, s.Name, s.Description, s.MemberCount, s.CreatedAt, s.UpdatedAt)).ToList();
    }
}
