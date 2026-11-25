using ERP.Modules.Crm.Domain.InboxSettings;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Repositories;

public class WhatsAppTemplateRepository : IWhatsAppTemplateRepository
{
    private readonly CrmDbContext _db;

    public WhatsAppTemplateRepository(CrmDbContext db) => _db = db;

    public async Task<IReadOnlyList<WhatsAppMessageTemplate>> GetAllAsync(CancellationToken ct)
        => await _db.WhatsAppMessageTemplates
                    .OrderBy(t => t.Name)
                    .ToListAsync(ct);

    public async Task<IReadOnlyList<WhatsAppMessageTemplate>> GetByChannelAsync(string channel, CancellationToken ct)
        => await _db.WhatsAppMessageTemplates
                    .Where(t => t.Channel == channel)
                    .OrderBy(t => t.Name)
                    .ToListAsync(ct);

    public Task<WhatsAppMessageTemplate?> GetByIdAsync(Guid id, CancellationToken ct)
        => _db.WhatsAppMessageTemplates.FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<WhatsAppMessageTemplate?> GetByMetaIdAsync(string metaTemplateId, CancellationToken ct)
        => _db.WhatsAppMessageTemplates.FirstOrDefaultAsync(t => t.MetaTemplateId == metaTemplateId, ct);

    public async Task AddAsync(WhatsAppMessageTemplate template, CancellationToken ct)
        => await _db.WhatsAppMessageTemplates.AddAsync(template, ct);

    public void Remove(WhatsAppMessageTemplate template)
        => _db.WhatsAppMessageTemplates.Remove(template);
}
