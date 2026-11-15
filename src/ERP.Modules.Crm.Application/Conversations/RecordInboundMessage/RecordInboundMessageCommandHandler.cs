using ERP.Modules.Crm.Application.Automation;
using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.RecordInboundMessage;

public class RecordInboundMessageCommandHandler : IRequestHandler<RecordInboundMessageCommand, ConversationDetailDto>
{
    private readonly IConversationRepository _repo;
    private readonly IAssignmentRuleRepository _rules;
    private readonly IConversationReadService _readService;
    private readonly IConversationNotifier _notifier;
    private readonly IAutomationExecutor _automation;
    private readonly IUnitOfWork _uow;
    private readonly ERP.BuildingBlocks.MultiTenancy.ITenantContext _tenantContext;

    public RecordInboundMessageCommandHandler(
        IConversationRepository repo,
        IAssignmentRuleRepository rules,
        IConversationReadService readService,
        IConversationNotifier notifier,
        IAutomationExecutor automation,
        IUnitOfWork uow,
        ERP.BuildingBlocks.MultiTenancy.ITenantContext tenantContext)
    {
        _repo = repo;
        _rules = rules;
        _readService = readService;
        _notifier = notifier;
        _automation = automation;
        _uow = uow;
        _tenantContext = tenantContext;
    }

    public async Task<ConversationDetailDto> Handle(RecordInboundMessageCommand request, CancellationToken cancellationToken)
    {
        // Idempotency: skip if this WhatsApp message was already processed (Meta retries on 5xx)
        if (request.ExternalMessageId is not null)
        {
            var existing = await _repo.GetMessageByExternalIdAsync(request.ExternalMessageId, cancellationToken);
            if (existing is not null)
                return (await _readService.GetByIdAsync(existing.ConversationId, cancellationToken))!;
        }

        var conversation = await _repo.GetByExternalIdAsync(request.Channel, request.ExternalId, cancellationToken);
        var isNew = conversation is null;

        if (isNew)
        {
            conversation = Conversation.Open(
                _tenantContext.TenantId, request.Channel, request.ExternalId, request.SenderName);
            _repo.Add(conversation);

            // Apply first matching auto-assignment rule to new conversations
            var channelName = request.Channel.ToString();
            var rules = await _rules.GetAllAsync(cancellationToken);
            foreach (var rule in rules.OrderBy(r => r.Priority))
            {
                var assignment = rule.TryAssign(channelName);
                if (assignment is not null)
                {
                    conversation.Assign(assignment.Value.AgentId, assignment.Value.AgentName);
                    break;
                }
            }
        }

        var msg = conversation.AddInbound(request.Body, request.SenderName, request.AttachmentUrl, request.AttachmentType);
        _repo.AddMessage(msg);
        await _uow.SaveChangesAsync(cancellationToken);

        // Trigger automation flows — awaited so scoped services (DbContext, delivery) remain alive
        await _automation.TriggerOnInboundAsync(conversation, isNew, request.Body, cancellationToken, request.ButtonPayload);

        var detail = (await _readService.GetByIdAsync(conversation.Id, cancellationToken))!;

        // Push to all connected agents in the tenant (fire-and-forget)
        _ = _notifier.NotifyNewMessageAsync(_tenantContext.TenantId, detail, CancellationToken.None);

        return detail;
    }
}
