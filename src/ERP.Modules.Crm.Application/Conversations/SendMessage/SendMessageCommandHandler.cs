using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.SendMessage;

public class SendMessageCommandHandler : IRequestHandler<SendMessageCommand, MessageDto>
{
    private readonly ERP.Modules.Crm.Domain.Conversations.IConversationRepository _repo;
    private readonly IUnitOfWork _uow;

    public SendMessageCommandHandler(
        ERP.Modules.Crm.Domain.Conversations.IConversationRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task<MessageDto> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _repo.GetByIdAsync(request.ConversationId, cancellationToken)
            ?? throw new ERP.BuildingBlocks.Domain.DomainException("Conversation not found.");

        var msg = conversation.AddOutbound(request.Body, request.AgentName);
        await _uow.SaveChangesAsync(cancellationToken);

        return new MessageDto(msg.Id, msg.Direction.ToString(), msg.Body, msg.SenderName, msg.SentAt);
    }
}
