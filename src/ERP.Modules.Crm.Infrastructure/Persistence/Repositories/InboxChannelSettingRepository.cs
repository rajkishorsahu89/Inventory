using ERP.Modules.Crm.Domain.Conversations;
using ERP.Modules.Crm.Domain.InboxSettings;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Repositories;

public class InboxChannelSettingRepository : IInboxChannelSettingRepository
{
    private readonly CrmDbContext _db;

    public InboxChannelSettingRepository(CrmDbContext db) => _db = db;

    public Task<InboxChannelSetting?> GetByChannelAsync(Channel channel, CancellationToken ct)
        => _db.InboxChannelSettings.FirstOrDefaultAsync(x => x.Channel == channel, ct);

    public Task<InboxChannelSetting?> GetByChannelForWebhookAsync(Channel channel, CancellationToken ct)
        => _db.InboxChannelSettings.IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Channel == channel && x.IsEnabled, ct);

    public Task<IReadOnlyList<InboxChannelSetting>> GetAllAsync(CancellationToken ct)
        => _db.InboxChannelSettings.ToListAsync(ct)
            .ContinueWith(t => (IReadOnlyList<InboxChannelSetting>)t.Result, ct);

    public void Add(InboxChannelSetting setting) => _db.InboxChannelSettings.Add(setting);
}
