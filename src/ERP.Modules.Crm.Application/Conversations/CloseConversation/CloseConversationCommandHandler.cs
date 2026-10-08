using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.CloseConversation;

public class CloseConversationCommandHandler : IRequestHandler<CloseConversationCommand>
{
    private readonly ERP.Modules.Crm.Domain.Conversations.IConversationRepository _repo;
    private readonly IUnitOfWork _uow;

    public CloseConversationCommandHandler(
        ERP.Modules.Crm.Domain.Conversations.IConversationRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task Handle(CloseConversationCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _repo.GetByIdAsync(request.ConversationId, cancellationToken)
            ?? throw new ERP.BuildingBlocks.Domain.DomainException("Conversation not found.");

        conversation.Close();
        await _uow.SaveChangesAsync(cancellationToken);
    }
}
