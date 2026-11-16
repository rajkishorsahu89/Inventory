using ERP.Modules.Crm.Application.FollowUps.GetOverdueFollowUpCount;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class FollowUpReadService : IFollowUpReadService
{
    private readonly CrmDbContext _db;

    public FollowUpReadService(CrmDbContext db) => _db = db;

    public async Task<int> GetOverdueCount(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var leads = await _db.Leads.CountAsync(l => l.FollowUpAt != null && l.FollowUpAt < now, cancellationToken);
        var contacts = await _db.Contacts.CountAsync(c => c.FollowUpAt != null && c.FollowUpAt < now, cancellationToken);
        return leads + contacts;
    }
}
