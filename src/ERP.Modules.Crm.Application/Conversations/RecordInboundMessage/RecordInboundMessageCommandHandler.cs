using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.RecordInboundMessage;

public class RecordInboundMessageCommandHandler : IRequestHandler<RecordInboundMessageCommand, ConversationDetailDto>
{
    private readonly IConversationRepository _repo;
    private readonly IConversationReadService _readService;
    private readonly IConversationNotifier _notifier;
    private readonly IUnitOfWork _uow;
    private readonly ERP.BuildingBlocks.MultiTenancy.ITenantContext _tenantContext;

    public RecordInboundMessageCommandHandler(
        IConversationRepository repo,
        IConversationReadService readService,
        IConversationNotifier notifier,
        IUnitOfWork uow,
        ERP.BuildingBlocks.MultiTenancy.ITenantContext tenantContext)
    {
        _repo = repo;
        _readService = readService;
        _notifier = notifier;
        _uow = uow;
        _tenantContext = tenantContext;
    }

    public async Task<ConversationDetailDto> Handle(RecordInboundMessageCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _repo.GetByExternalIdAsync(request.Channel, request.ExternalId, cancellationToken);

        if (conversation is null)
        {
            conversation = Conversation.Open(
                _tenantContext.TenantId, request.Channel, request.ExternalId, request.SenderName);
            _repo.Add(conversation);
        }

        conversation.AddInbound(request.Body, request.SenderName);
        await _uow.SaveChangesAsync(cancellationToken);

        var detail = (await _readService.GetByIdAsync(conversation.Id, cancellationToken))!;

        // Push to all connected agents in the tenant (fire-and-forget)
        _ = _notifier.NotifyNewMessageAsync(_tenantContext.TenantId, detail, CancellationToken.None);

        return detail;
    }
}
