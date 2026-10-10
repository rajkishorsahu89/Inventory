using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ERP.Api.Hubs;

[Authorize]
public class CrmInboxHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var tenantId = Context.User?.FindFirst("tid")?.Value;
        if (!string.IsNullOrEmpty(tenantId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"tenant:{tenantId}");
            // Per-agent group so the notifier can push assignments to a specific agent.
            var agentId = Context.User?.FindFirst("sub")?.Value;
            if (!string.IsNullOrEmpty(agentId))
                await Groups.AddToGroupAsync(Context.ConnectionId, $"agent:{tenantId}:{agentId}");
        }
        await base.OnConnectedAsync();
    }

    public async Task StartTyping(string conversationId)
    {
        var tenantId = Context.User?.FindFirst("tid")?.Value;
        if (string.IsNullOrEmpty(tenantId)) return;
        var agentName = GetAgentName();
        await Clients.GroupExcept($"tenant:{tenantId}", Context.ConnectionId)
            .SendAsync("AgentTyping", new { conversationId, agentName });
    }

    public async Task StopTyping(string conversationId)
    {
        var tenantId = Context.User?.FindFirst("tid")?.Value;
        if (string.IsNullOrEmpty(tenantId)) return;
        await Clients.GroupExcept($"tenant:{tenantId}", Context.ConnectionId)
            .SendAsync("AgentStoppedTyping", new { conversationId });
    }

    private string GetAgentName()
    {
        var given = Context.User?.FindFirst("given_name")?.Value ?? "";
        var family = Context.User?.FindFirst("family_name")?.Value ?? "";
        var name = $"{given} {family}".Trim();
        return string.IsNullOrEmpty(name) ? "Agent" : name;
    }
}
