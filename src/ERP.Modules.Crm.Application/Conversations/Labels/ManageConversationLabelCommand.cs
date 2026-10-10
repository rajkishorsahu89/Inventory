using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.Labels;

public record ManageConversationLabelCommand(Guid ConversationId, Guid LabelId, bool Add) : IRequest;

public class ManageConversationLabelCommandHandler : IRequestHandler<ManageConversationLabelCommand>
{
    private readonly IConversationRepository _conversations;
    private readonly IConversationLabelRepository _labels;
    private readonly IUnitOfWork _uow;

    public ManageConversationLabelCommandHandler(
        IConversationRepository conversations,
        IConversationLabelRepository labels,
        IUnitOfWork uow)
    {
        _conversations = conversations;
        _labels = labels;
        _uow = uow;
    }

    public async Task Handle(ManageConversationLabelCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _conversations.GetByIdAsync(request.ConversationId, cancellationToken)
            ?? throw new InvalidOperationException("Conversation not found.");

        if (request.Add)
        {
            var label = await _labels.GetByIdAsync(request.LabelId, cancellationToken)
                ?? throw new InvalidOperationException("Label not found.");
            conversation.AddLabel(label);
        }
        else
        {
            conversation.RemoveLabel(request.LabelId);
        }

        await _uow.SaveChangesAsync(cancellationToken);
    }
}
