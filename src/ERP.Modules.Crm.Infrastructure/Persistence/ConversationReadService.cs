using ERP.Modules.Crm.Application.Conversations;
using ERP.Modules.Crm.Domain.Conversations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class ConversationReadService : IConversationReadService
{
    private readonly CrmDbContext _db;

    public ConversationReadService(CrmDbContext db) => _db = db;

    public async Task<IReadOnlyList<ConversationDto>> GetAllAsync(string? search, CancellationToken cancellationToken)
    {
        var query = _db.Conversations
            .Include(c => c.Messages)
            .Include(c => c.Labels)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c =>
                c.ContactName.Contains(search) ||
                c.ExternalId.Contains(search));

        var conversations = await query
            .OrderByDescending(c => c.LastMessageAt)
            .ToListAsync(cancellationToken);

        return conversations.Select(ToDto).ToList();
    }

    public async Task<ConversationDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var c = await _db.Conversations
            .Include(c => c.Messages.OrderBy(m => m.SentAt))
            .Include(c => c.Labels)
            .FirstOrDefaultAsync(conv => conv.Id == id, cancellationToken);

        if (c is null) return null;

        var messages = c.Messages
            .OrderBy(m => m.SentAt)
            .Select(m => new MessageDto(
                m.Id, m.Direction.ToString(), m.Body, m.SenderName, m.SentAt,
                m.AttachmentUrl, m.AttachmentType, m.IsNote, m.DeliveryStatus.ToString()))
            .ToList();

        var labels = c.Labels.Select(l => new ConversationLabelDto(l.Id, l.Name, l.Color)).ToList();

        return new ConversationDetailDto(
            c.Id, c.Channel.ToString(), c.Status.ToString(),
            c.ExternalId, c.ContactName, c.LeadId, c.ContactId,
            c.CreatedAt, c.LastMessageAt, c.UnreadCount, messages,
            c.AssignedAgentId, c.AssignedAgentName,
            labels, c.CsatScore, c.SnoozeUntil);
    }

    public async Task<IReadOnlyList<MessageSearchResultDto>> SearchMessagesAsync(string q, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(q)) return [];

        var results = await _db.ConversationMessages
            .Where(m => !m.IsNote && m.Body.Contains(q))
            .OrderByDescending(m => m.SentAt)
            .Take(50)
            .Join(_db.Conversations,
                m => m.ConversationId,
                c => c.Id,
                (m, c) => new MessageSearchResultDto(
                    c.Id, c.ContactName, c.Channel.ToString(),
                    m.Id, m.Body, m.SentAt, m.SenderName, m.Direction.ToString()))
            .ToListAsync(cancellationToken);

        return results;
    }

    private static ConversationDto ToDto(Domain.Conversations.Conversation c)
    {
        var last = c.Messages
            .Where(m => !m.IsNote)
            .OrderByDescending(m => m.SentAt)
            .FirstOrDefault();
        var lastInbound = c.Messages
            .Where(m => m.Direction == MessageDirection.Inbound)
            .OrderByDescending(m => m.SentAt)
            .FirstOrDefault();
        var labels = c.Labels.Select(l => new ConversationLabelDto(l.Id, l.Name, l.Color)).ToList();

        return new ConversationDto(
            c.Id, c.Channel.ToString(), c.Status.ToString(),
            c.ExternalId, c.ContactName, c.LeadId, c.ContactId,
            c.CreatedAt, c.LastMessageAt, c.UnreadCount,
            last?.Body ?? string.Empty,
            c.AssignedAgentId, c.AssignedAgentName,
            lastInbound?.SentAt, labels, c.CsatScore, c.SnoozeUntil);
    }
}
