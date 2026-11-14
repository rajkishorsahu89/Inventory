using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Application.Conversations;
using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.StartConversation;

public class StartConversationCommandHandler : IRequestHandler<StartConversationCommand, ConversationDetailDto>
{
    private readonly IConversationRepository _repo;
    private readonly IConversationReadService _readService;
    private readonly IMessageDeliveryService _delivery;
    private readonly IUnitOfWork _uow;
    private readonly ITenantContext _tenant;

    public StartConversationCommandHandler(
        IConversationRepository repo,
        IConversationReadService readService,
        IMessageDeliveryService delivery,
        IUnitOfWork uow,
        ITenantContext tenant)
    {
        _repo = repo;
        _readService = readService;
        _delivery = delivery;
        _uow = uow;
        _tenant = tenant;
    }

    public async Task<ConversationDetailDto> Handle(StartConversationCommand request, CancellationToken ct)
    {
        if (!Enum.TryParse<Channel>(request.Channel, ignoreCase: true, out var channel))
            throw new ERP.BuildingBlocks.Domain.DomainException($"Unknown channel '{request.Channel}'.");

        var conversation = Conversation.Open(
            _tenant.TenantId, channel, request.ExternalId.Trim(), request.ContactName.Trim());
        _repo.Add(conversation);

        conversation.AddOutbound(request.Body, request.AgentName);
        await _uow.SaveChangesAsync(ct);

        // Deliver the first message (fire-and-forget errors — the conversation is already saved)
        try
        {
            var (externalId, _) = await _delivery.DeliverAsync(
                channel, request.ExternalId.Trim(), request.Body,
                _tenant.TenantId, null, null, null, null, ct);

            if (!string.IsNullOrWhiteSpace(externalId))
            {
                var msg = conversation.Messages.Last();
                msg.SetExternalMessageId(externalId);
                await _uow.SaveChangesAsync(CancellationToken.None);
            }
        }
        catch { /* non-fatal — conversation is saved, delivery will show as failed */ }

        return (await _readService.GetByIdAsync(conversation.Id, ct))!;
    }
}
