using ERP.Modules.Crm.Domain.Conversations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Repositories;

public class ConversationLabelRepository : IConversationLabelRepository
{
    private readonly CrmDbContext _db;

    public ConversationLabelRepository(CrmDbContext db) => _db = db;

    public async Task<IReadOnlyList<ConversationLabel>> GetAllAsync(CancellationToken cancellationToken)
        => await _db.ConversationLabels.OrderBy(l => l.Name).ToListAsync(cancellationToken);

    public Task<ConversationLabel?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => _db.ConversationLabels.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public void Add(ConversationLabel label) => _db.ConversationLabels.Add(label);

    public void Remove(ConversationLabel label) => _db.ConversationLabels.Remove(label);
}
