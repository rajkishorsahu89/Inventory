using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.SocialPages;
using MediatR;

namespace ERP.Modules.Crm.Application.SocialPages.DisconnectPage;

public class DisconnectPageCommandHandler : IRequestHandler<DisconnectPageCommand>
{
    private readonly ISocialPageRepository _repo;
    private readonly IUnitOfWork _uow;

    public DisconnectPageCommandHandler(ISocialPageRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task Handle(DisconnectPageCommand request, CancellationToken ct)
    {
        var connection = await _repo.GetByIdAsync(request.ConnectionId, ct)
            ?? throw new DomainException("Page connection not found.");

        _repo.Remove(connection);
        await _uow.SaveChangesAsync(ct);
    }
}
