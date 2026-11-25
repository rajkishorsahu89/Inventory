using ERP.Modules.Crm.Domain.AudienceSegments;
using MediatR;

namespace ERP.Modules.Crm.Application.AudienceSegments.GetSegmentMembers;

public record GetSegmentMembersQuery(Guid SegmentId) : IRequest<IReadOnlyList<AudienceSegmentMemberDto>>;

public class GetSegmentMembersQueryHandler : IRequestHandler<GetSegmentMembersQuery, IReadOnlyList<AudienceSegmentMemberDto>>
{
    private readonly IAudienceSegmentRepository _repo;

    public GetSegmentMembersQueryHandler(IAudienceSegmentRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<AudienceSegmentMemberDto>> Handle(GetSegmentMembersQuery request, CancellationToken ct)
    {
        var members = await _repo.GetMembersAsync(request.SegmentId, ct);
        return members.Select(m => new AudienceSegmentMemberDto(m.Id, m.Phone, m.ContactName, m.ContactId)).ToList();
    }
}
