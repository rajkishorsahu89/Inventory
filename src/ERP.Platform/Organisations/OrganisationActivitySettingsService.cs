using ERP.BuildingBlocks.Domain;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Organisations;

public class OrganisationActivitySettingsService : IOrganisationActivitySettingsService
{
    private readonly PlatformDbContext _db;

    public OrganisationActivitySettingsService(PlatformDbContext db) => _db = db;

    public async Task<OrganisationActivitySettingsDto?> Get(Guid organisationId, CancellationToken cancellationToken)
    {
        var raw = await _db.Organisations
            .Where(o => o.Id == organisationId)
            .Select(o => new { o.ActivityMonitoringEnabled, o.ActivityWatchSyncEnabled })
            .SingleOrDefaultAsync(cancellationToken);

        return raw is null ? null : new OrganisationActivitySettingsDto(raw.ActivityMonitoringEnabled, raw.ActivityWatchSyncEnabled);
    }

    public async Task Update(Guid organisationId, bool activityMonitoringEnabled, bool activityWatchSyncEnabled, CancellationToken cancellationToken)
    {
        var org = await _db.Organisations.SingleOrDefaultAsync(o => o.Id == organisationId, cancellationToken)
            ?? throw new DomainException("Organisation not found.");

        org.SetActivityMonitoring(activityMonitoringEnabled, activityWatchSyncEnabled);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
