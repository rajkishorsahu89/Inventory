namespace ERP.BuildingBlocks.MultiTenancy;

// Resolves the current tenant's configured timezone (Organisation.Timezone,
// itself a validated TimeZoneInfo id — see Organisation.UpdateProfile) for the
// handful of places that need to convert a stored UTC instant to the tenant's
// own wall-clock time, e.g. attendance lateness. Lives here rather than in
// ERP.Platform's Organisations folder so modules that don't otherwise depend on
// ERP.Platform (HR.Infrastructure among them) can still consume it, same
// reasoning as ITenantContext itself.
public interface IOrganisationTimeZoneProvider
{
    Task<TimeZoneInfo> GetTimeZoneAsync(CancellationToken cancellationToken);
}
