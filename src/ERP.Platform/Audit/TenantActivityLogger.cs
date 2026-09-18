using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Audit;

public class TenantActivityLogger : ITenantActivityLogger, ITenantActivityReadService
{
    private readonly PlatformDbContext _db;

    public TenantActivityLogger(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task Record(Guid tenantId, Guid userId, string action, string details, CancellationToken cancellationToken)
    {
        _db.TenantActivityLog.Add(TenantActivityLog.Record(tenantId, userId, action, details));
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TenantActivityLogEntryDto>> GetRecent(Guid tenantId, int take, CancellationToken cancellationToken)
        => await _db.TenantActivityLog
            .AsNoTracking()
            .Where(a => a.TenantId == tenantId)
            .OrderByDescending(a => a.OccurredAt)
            .Take(take)
            .Join(_db.Users.AsNoTracking(), a => a.UserId, u => u.Id, (a, u) => new TenantActivityLogEntryDto(
                a.Id, a.Action, a.Details, u.FirstName + " " + u.LastName, u.Email, a.OccurredAt))
            .ToListAsync(cancellationToken);
}
