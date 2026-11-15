using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.DeleteConversation;

public class DeleteConversationCommandHandler : IRequestHandler<DeleteConversationCommand>
{
    private readonly IConversationRepository _repo;
    private readonly IUnitOfWork _uow;

    public DeleteConversationCommandHandler(IConversationRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task Handle(DeleteConversationCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _repo.GetByIdAsync(request.ConversationId, cancellationToken)
            ?? throw new ERP.BuildingBlocks.Domain.DomainException("Conversation not found.");

        _repo.Remove(conversation);
        await _uow.SaveChangesAsync(cancellationToken);
    }
}
