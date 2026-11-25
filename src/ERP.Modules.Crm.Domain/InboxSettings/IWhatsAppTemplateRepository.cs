namespace ERP.Modules.Crm.Domain.InboxSettings;

public interface IWhatsAppTemplateRepository
{
    Task<IReadOnlyList<WhatsAppMessageTemplate>> GetAllAsync(CancellationToken ct);
    Task<IReadOnlyList<WhatsAppMessageTemplate>> GetByChannelAsync(string channel, CancellationToken ct);
    Task<WhatsAppMessageTemplate?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<WhatsAppMessageTemplate?> GetByMetaIdAsync(string metaTemplateId, CancellationToken ct);
    Task AddAsync(WhatsAppMessageTemplate template, CancellationToken ct);
    void Remove(WhatsAppMessageTemplate template);
}
