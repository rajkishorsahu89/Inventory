using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.AudienceSegments;
using MediatR;

namespace ERP.Modules.Crm.Application.AudienceSegments.UpdateSegment;

public record UpdateSegmentCommand(Guid Id, string Name, string Description) : IRequest;

public class UpdateSegmentCommandHandler : IRequestHandler<UpdateSegmentCommand>
{
    private readonly IAudienceSegmentRepository _repo;

    public UpdateSegmentCommandHandler(IAudienceSegmentRepository repo) => _repo = repo;

    public async Task Handle(UpdateSegmentCommand request, CancellationToken ct)
    {
        var segment = await _repo.GetByIdAsync(request.Id, ct)
            ?? throw new DomainException("Segment not found.");
        segment.Update(request.Name, request.Description);
        await _repo.SaveChangesAsync(ct);
    }
}
