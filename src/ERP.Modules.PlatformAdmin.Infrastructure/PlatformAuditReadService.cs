using ERP.Modules.PlatformAdmin.Application.Audit;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.PlatformAdmin.Infrastructure;

public class PlatformAuditReadService : IPlatformAuditReadService
{
    private readonly PlatformDbContext _db;

    public PlatformAuditReadService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AuditLogEntryDto>> GetRecent(int take, CancellationToken cancellationToken)
        => await (
            from a in _db.PlatformAuditLog.AsNoTracking()
            join o in _db.Organisations.AsNoTracking()
                on a.TargetOrganisationId equals o.Id into orgGroup
            from org in orgGroup.DefaultIfEmpty()
            orderby a.OccurredAt descending
            select new AuditLogEntryDto(
                a.Id,
                a.PlatformUserId,
                a.Action,
                a.TargetOrganisationId,
                org == null ? null : org.Name,
                a.Details,
                a.OccurredAt))
            .Take(take)
            .ToListAsync(cancellationToken);
}
