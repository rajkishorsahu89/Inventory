using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.AudienceSegments;
using MediatR;

namespace ERP.Modules.Crm.Application.AudienceSegments.SetSegmentMembers;

public record MemberInput(string Phone, string ContactName, Guid? ContactId = null);

public record SetSegmentMembersCommand(Guid SegmentId, IReadOnlyList<MemberInput> Members) : IRequest;

public class SetSegmentMembersCommandHandler : IRequestHandler<SetSegmentMembersCommand>
{
    private readonly IAudienceSegmentRepository _repo;
    private readonly ITenantContext _tenant;

    public SetSegmentMembersCommandHandler(IAudienceSegmentRepository repo, ITenantContext tenant)
    {
        _repo = repo;
        _tenant = tenant;
    }

    public async Task Handle(SetSegmentMembersCommand request, CancellationToken ct)
    {
        var segment = await _repo.GetByIdAsync(request.SegmentId, ct)
            ?? throw new DomainException("Segment not found.");

        var members = request.Members.Select(m =>
            AudienceSegmentMember.Create(_tenant.TenantId, request.SegmentId, m.Phone, m.ContactName, m.ContactId)).ToList();

        await _repo.SetMembersAsync(request.SegmentId, members, ct);
        segment.SetMemberCount(members.Count);
        await _repo.SaveChangesAsync(ct);
    }
}
