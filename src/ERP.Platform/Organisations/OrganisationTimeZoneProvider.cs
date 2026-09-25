using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Organisations;

public class OrganisationTimeZoneProvider : IOrganisationTimeZoneProvider
{
    // Falls back to IST both when an org hasn't set a timezone yet (Timezone is
    // optional — see Organisation.cs) and, defensively, if a previously-valid id
    // somehow no longer resolves on this machine. IST rather than UTC because
    // that's this product's actual dominant tenant base (PAN/TAN/PF/ESI/INR
    // throughout) — the same reasoning AttendanceReadService used before this
    // provider existed.
    private static readonly TimeZoneInfo DefaultTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");

    private readonly PlatformDbContext _db;
    private readonly ITenantContext _tenantContext;

    public OrganisationTimeZoneProvider(PlatformDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<TimeZoneInfo> GetTimeZoneAsync(CancellationToken cancellationToken)
    {
        var timezone = await _db.Organisations
            .Where(o => o.Id == _tenantContext.TenantId)
            .Select(o => o.Timezone)
            .SingleOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(timezone))
            return DefaultTimeZone;

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timezone);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return DefaultTimeZone;
        }
    }
}
