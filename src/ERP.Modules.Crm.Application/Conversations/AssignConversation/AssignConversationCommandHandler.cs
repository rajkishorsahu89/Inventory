using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.AssignConversation;

public class AssignConversationCommandHandler : IRequestHandler<AssignConversationCommand>
{
    private readonly IConversationRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IConversationNotifier _notifier;
    private readonly ITenantContext _tenant;

    public AssignConversationCommandHandler(
        IConversationRepository repo, IUnitOfWork uow,
        IConversationNotifier notifier, ITenantContext tenant)
    {
        _repo = repo;
        _uow = uow;
        _notifier = notifier;
        _tenant = tenant;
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

        // Notify the newly assigned agent so their inbox highlights the conversation.
        if (request.AgentId.HasValue)
        {
            var summary = new ConversationDto(
                conversation.Id, conversation.Channel.ToString(), conversation.Status.ToString(),
                conversation.ExternalId, conversation.ContactName,
                conversation.LeadId, conversation.ContactId,
                conversation.CreatedAt, conversation.LastMessageAt, conversation.UnreadCount,
                string.Empty, conversation.AssignedAgentId, conversation.AssignedAgentName);

            await _notifier.NotifyConversationAssignedAsync(
                _tenant.TenantId, request.AgentId.Value, summary, cancellationToken);
        }
    }
}
