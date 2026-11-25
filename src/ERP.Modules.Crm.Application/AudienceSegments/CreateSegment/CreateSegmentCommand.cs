using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.AudienceSegments;
using MediatR;

namespace ERP.Modules.Crm.Application.AudienceSegments.CreateSegment;

public record CreateSegmentCommand(string Name, string Description) : IRequest<Guid>;

public class CreateSegmentCommandHandler : IRequestHandler<CreateSegmentCommand, Guid>
{
    private readonly IAudienceSegmentRepository _repo;
    private readonly ITenantContext _tenant;

    public CreateSegmentCommandHandler(IAudienceSegmentRepository repo, ITenantContext tenant)
    {
        _repo = repo;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(CreateSegmentCommand request, CancellationToken ct)
    {
        var segment = AudienceSegment.Create(_tenant.TenantId, request.Name, request.Description);
        await _repo.AddAsync(segment, ct);
        await _repo.SaveChangesAsync(ct);
        return segment.Id;
    }
}
