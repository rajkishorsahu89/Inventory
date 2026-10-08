namespace ERP.Modules.Crm.Application.Conversations;

public interface IConversationNotifier
{
    Task NotifyNewMessageAsync(Guid tenantId, ConversationDetailDto detail, CancellationToken ct);
    Task NotifyConversationUpdatedAsync(Guid tenantId, ConversationDto summary, CancellationToken ct);
}
