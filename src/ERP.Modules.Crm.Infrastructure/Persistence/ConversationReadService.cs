using ERP.Modules.Crm.Application.Conversations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class ConversationReadService : IConversationReadService
{
    private readonly CrmDbContext _db;

    public ConversationReadService(CrmDbContext db) => _db = db;

    public async Task<IReadOnlyList<ConversationDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var conversations = await _db.Conversations
            .Include(c => c.Messages)
            .OrderByDescending(c => c.LastMessageAt)
            .ToListAsync(cancellationToken);

        return conversations.Select(c =>
        {
            var last = c.Messages.OrderByDescending(m => m.SentAt).FirstOrDefault();
            return new ConversationDto(
                c.Id, c.Channel.ToString(), c.Status.ToString(),
                c.ExternalId, c.ContactName, c.LeadId, c.ContactId,
                c.CreatedAt, c.LastMessageAt, c.UnreadCount,
                last?.Body ?? string.Empty,
                c.AssignedAgentId, c.AssignedAgentName);
        }).ToList();
    }

    public async Task<ConversationDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var c = await _db.Conversations
            .Include(c => c.Messages.OrderBy(m => m.SentAt))
            .FirstOrDefaultAsync(conv => conv.Id == id, cancellationToken);

        if (c is null) return null;

        var messages = c.Messages
            .OrderBy(m => m.SentAt)
            .Select(m => new MessageDto(m.Id, m.Direction.ToString(), m.Body, m.SenderName, m.SentAt))
            .ToList();

        return new ConversationDetailDto(
            c.Id, c.Channel.ToString(), c.Status.ToString(),
            c.ExternalId, c.ContactName, c.LeadId, c.ContactId,
            c.CreatedAt, c.LastMessageAt, c.UnreadCount, messages,
            c.AssignedAgentId, c.AssignedAgentName);
    }
}
