using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.RecordCsat;

public record RecordCsatCommand(Guid ConversationId, int Score) : IRequest;

public class RecordCsatCommandHandler : IRequestHandler<RecordCsatCommand>
{
    private readonly IConversationRepository _repo;
    private readonly IUnitOfWork _uow;

    public RecordCsatCommandHandler(IConversationRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task Handle(RecordCsatCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _repo.GetByIdAsync(request.ConversationId, cancellationToken)
            ?? throw new InvalidOperationException("Conversation not found.");

        conversation.RecordCsat(request.Score);
        await _uow.SaveChangesAsync(cancellationToken);
    }
}
