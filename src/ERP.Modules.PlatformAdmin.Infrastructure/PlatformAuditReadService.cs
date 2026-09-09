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
        => await _db.PlatformAuditLog
            .AsNoTracking()
            .OrderByDescending(a => a.OccurredAt)
            .Take(take)
            .Select(a => new AuditLogEntryDto(a.Id, a.PlatformUserId, a.Action, a.TargetOrganisationId, a.Details, a.OccurredAt))
            .ToListAsync(cancellationToken);
}
