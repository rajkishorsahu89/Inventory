using ERP.Modules.Crm.Application.Conversations.GetAgentWorkload;
using ERP.Modules.Crm.Domain.Conversations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class InboxWorkloadReadService : IInboxWorkloadReadService
{
    private readonly CrmDbContext _db;

    public InboxWorkloadReadService(CrmDbContext db) => _db = db;

    public async Task<IReadOnlyList<AgentWorkloadDto>> GetAsync(CancellationToken ct)
    {
        var active = await _db.Conversations
            .Where(c => c.AssignedAgentId != null && c.Status != ConversationStatus.Closed)
            .ToListAsync(ct);

        return active
            .GroupBy(c => new { c.AssignedAgentId, c.AssignedAgentName })
            .Select(g => new AgentWorkloadDto(
                g.Key.AssignedAgentId!.Value.ToString(),
                g.Key.AssignedAgentName ?? "Unknown",
                g.Count(c => c.Status == ConversationStatus.Open),
                g.Count(c => c.Status == ConversationStatus.Pending)))
            .OrderByDescending(x => x.Open + x.Pending)
            .ToList();
    }
}
