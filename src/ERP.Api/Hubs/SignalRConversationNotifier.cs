using ERP.Modules.Crm.Application.Conversations;
using Microsoft.AspNetCore.SignalR;

namespace ERP.Api.Hubs;

public class SignalRConversationNotifier : IConversationNotifier
{
    private readonly IHubContext<CrmInboxHub> _hub;

    public SignalRConversationNotifier(IHubContext<CrmInboxHub> hub) => _hub = hub;

    public Task NotifyNewMessageAsync(Guid tenantId, ConversationDetailDto detail, CancellationToken ct)
        => _hub.Clients.Group($"tenant:{tenantId}").SendAsync("NewMessage", detail, ct);

    public Task NotifyConversationUpdatedAsync(Guid tenantId, ConversationDto summary, CancellationToken ct)
        => _hub.Clients.Group($"tenant:{tenantId}").SendAsync("ConversationUpdated", summary, ct);

    public Task NotifyConversationAssignedAsync(Guid tenantId, Guid agentId, ConversationDto summary, CancellationToken ct)
        => _hub.Clients.Group($"agent:{tenantId}:{agentId}").SendAsync("ConversationAssigned", summary, ct);
}
