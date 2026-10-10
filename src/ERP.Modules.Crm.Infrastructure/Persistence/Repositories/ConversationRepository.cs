using ERP.Modules.Crm.Domain.Conversations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Repositories;

public class ConversationRepository : IConversationRepository
{
    private readonly CrmDbContext _db;

    public ConversationRepository(CrmDbContext db) => _db = db;

    public Task<Conversation?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => _db.Conversations
              .Include(c => c.Messages)
              .Include(c => c.Labels)
              .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<Conversation?> GetByExternalIdAsync(Channel channel, string externalId, CancellationToken cancellationToken)
        => _db.Conversations
              .Include(c => c.Messages)
              .Include(c => c.Labels)
              .FirstOrDefaultAsync(c => c.Channel == channel && c.ExternalId == externalId, cancellationToken);

    public Task<ConversationMessage?> GetMessageByExternalIdAsync(string externalMessageId, CancellationToken cancellationToken)
        => _db.ConversationMessages
              .FirstOrDefaultAsync(m => m.ExternalMessageId == externalMessageId, cancellationToken);

    public void Add(Conversation conversation) => _db.Conversations.Add(conversation);
}
