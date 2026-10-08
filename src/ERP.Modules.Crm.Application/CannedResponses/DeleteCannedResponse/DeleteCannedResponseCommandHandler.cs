using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.CannedResponses;
using MediatR;

namespace ERP.Modules.Crm.Application.CannedResponses.DeleteCannedResponse;

public class DeleteCannedResponseCommandHandler : IRequestHandler<DeleteCannedResponseCommand>
{
    private readonly ICannedResponseRepository _repo;
    private readonly IUnitOfWork _uow;

    public DeleteCannedResponseCommandHandler(ICannedResponseRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task Handle(DeleteCannedResponseCommand request, CancellationToken cancellationToken)
    {
        var entity = await _repo.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new DomainException("Canned response not found.");
        _repo.Remove(entity);
        await _uow.SaveChangesAsync(cancellationToken);
    }
}
