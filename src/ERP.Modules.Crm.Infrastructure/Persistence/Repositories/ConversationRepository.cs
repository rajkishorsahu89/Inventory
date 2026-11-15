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

    public void Remove(Conversation conversation) => _db.Conversations.Remove(conversation);

    public void AddMessage(ConversationMessage message)
    {
        // The message is normally discovered via navigation-collection snapshot comparison
        // during DetectChanges. This explicit call is a defensive guard for cases where
        // EF Core's navigation tracking misses the new entity (e.g. EF Core 10 behaviour
        // changes with global query filters). If the entity was already detected and is
        // in Added state we do nothing, otherwise we explicitly register it.
        if (_db.Entry(message).State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            _db.ConversationMessages.Add(message);
    }
}
