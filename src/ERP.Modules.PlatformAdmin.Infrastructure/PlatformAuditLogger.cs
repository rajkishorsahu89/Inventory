using ERP.Modules.PlatformAdmin.Application.Audit;
using ERP.Platform.Audit;
using ERP.Platform.Persistence;

namespace ERP.Modules.PlatformAdmin.Infrastructure;

public class PlatformAuditLogger : IPlatformAuditLogger
{
    private readonly PlatformDbContext _db;

    public PlatformAuditLogger(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task Record(Guid platformUserId, string action, Guid? targetOrganisationId, string details, CancellationToken cancellationToken)
    {
        _db.PlatformAuditLog.Add(PlatformAuditLog.Record(platformUserId, action, targetOrganisationId, details));
        await _db.SaveChangesAsync(cancellationToken);
    }
}
