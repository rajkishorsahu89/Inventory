using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.AssignConversation;

public class AssignConversationCommandHandler : IRequestHandler<AssignConversationCommand>
{
    private readonly IConversationRepository _repo;
    private readonly IUnitOfWork _uow;

    public AssignConversationCommandHandler(IConversationRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task Handle(AssignConversationCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _repo.GetByIdAsync(request.ConversationId, cancellationToken)
            ?? throw new DomainException("Conversation not found.");

        if (request.AgentId is null)
            conversation.Unassign();
        else
            conversation.Assign(request.AgentId.Value, request.AgentName ?? "Agent");

        await _uow.SaveChangesAsync(cancellationToken);
    }
}
