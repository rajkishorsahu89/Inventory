using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.ReopenConversation;

public class ReopenConversationCommandHandler : IRequestHandler<ReopenConversationCommand>
{
    private readonly ERP.Modules.Crm.Domain.Conversations.IConversationRepository _repo;
    private readonly IUnitOfWork _uow;

    public ReopenConversationCommandHandler(
        ERP.Modules.Crm.Domain.Conversations.IConversationRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task Handle(ReopenConversationCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _repo.GetByIdAsync(request.ConversationId, cancellationToken)
            ?? throw new ERP.BuildingBlocks.Domain.DomainException("Conversation not found.");

        conversation.Reopen();
        await _uow.SaveChangesAsync(cancellationToken);
    }
}
