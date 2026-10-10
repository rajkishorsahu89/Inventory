using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.Labels;

public record DeleteLabelCommand(Guid Id) : IRequest;

public class DeleteLabelCommandHandler : IRequestHandler<DeleteLabelCommand>
{
    private readonly IConversationLabelRepository _repo;
    private readonly IUnitOfWork _uow;

    public DeleteLabelCommandHandler(IConversationLabelRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task Handle(DeleteLabelCommand request, CancellationToken cancellationToken)
    {
        var label = await _repo.GetByIdAsync(request.Id, cancellationToken);
        if (label is not null)
        {
            _repo.Remove(label);
            await _uow.SaveChangesAsync(cancellationToken);
        }
    }
}
