using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.SnoozeConversation;

public class SnoozeConversationCommandHandler : IRequestHandler<SnoozeConversationCommand>
{
    private readonly IConversationRepository _repo;
    private readonly IUnitOfWork _uow;

    public SnoozeConversationCommandHandler(IConversationRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task Handle(SnoozeConversationCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _repo.GetByIdAsync(request.ConversationId, cancellationToken)
            ?? throw new DomainException("Conversation not found.");

        if (request.Until.HasValue)
            conversation.Snooze(request.Until.Value);
        else
            conversation.Unsnooze();

        await _uow.SaveChangesAsync(cancellationToken);
    }
}
