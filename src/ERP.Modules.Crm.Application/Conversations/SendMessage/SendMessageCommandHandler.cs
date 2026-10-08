using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.SendMessage;

public class SendMessageCommandHandler : IRequestHandler<SendMessageCommand, MessageDto>
{
    private readonly ERP.Modules.Crm.Domain.Conversations.IConversationRepository _repo;
    private readonly IMessageDeliveryService _delivery;
    private readonly IUnitOfWork _uow;

    public SendMessageCommandHandler(
        ERP.Modules.Crm.Domain.Conversations.IConversationRepository repo,
        IMessageDeliveryService delivery,
        IUnitOfWork uow)
    {
        _repo = repo;
        _delivery = delivery;
        _uow = uow;
    }

    public async Task<MessageDto> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _repo.GetByIdAsync(request.ConversationId, cancellationToken)
            ?? throw new ERP.BuildingBlocks.Domain.DomainException("Conversation not found.");

        var msg = conversation.AddOutbound(request.Body, request.AgentName);
        await _uow.SaveChangesAsync(cancellationToken);

        // Fire-and-forget delivery — don't block the API response on network latency
        _ = _delivery.DeliverAsync(
            conversation.Channel,
            conversation.ExternalId,
            request.Body,
            conversation.TenantId,
            CancellationToken.None);

        return new MessageDto(msg.Id, msg.Direction.ToString(), msg.Body, msg.SenderName, msg.SentAt);
    }
}
