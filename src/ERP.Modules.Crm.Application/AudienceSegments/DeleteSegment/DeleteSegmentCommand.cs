using ERP.Modules.Crm.Domain.AudienceSegments;
using MediatR;

namespace ERP.Modules.Crm.Application.AudienceSegments.DeleteSegment;

public record DeleteSegmentCommand(Guid Id) : IRequest;

public class DeleteSegmentCommandHandler : IRequestHandler<DeleteSegmentCommand>
{
    private readonly IAudienceSegmentRepository _repo;

    public DeleteSegmentCommandHandler(IAudienceSegmentRepository repo) => _repo = repo;

    public async Task Handle(DeleteSegmentCommand request, CancellationToken ct)
    {
        await _repo.DeleteAsync(request.Id, ct);
        await _repo.SaveChangesAsync(ct);
    }
}
