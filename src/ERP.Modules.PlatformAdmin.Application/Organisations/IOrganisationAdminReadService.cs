namespace ERP.Modules.PlatformAdmin.Application.Organisations;

// Deliberately cross-tenant (§10.2) — the only read port in the system allowed to
// see every Organisation at once. Backed by PlatformDbContext directly, which has
// no tenant query filter to begin with (Organisation/OrganisationModule ARE the
// tenant registry, so filtering them by "current tenant" would be circular).
public interface IOrganisationAdminReadService
{
    // Search matches on organisation name only (case-insensitive substring) — the
    // only field the admin list currently shows enough of to search by.
    Task<PagedResult<OrganisationSummaryDto>> ListOrganisations(string? search, int page, int pageSize, CancellationToken cancellationToken);
    Task<IReadOnlyList<ModuleEntitlementDto>> GetEntitlements(Guid organisationId, CancellationToken cancellationToken);
    Task<string?> GetOrganisationName(Guid organisationId, CancellationToken cancellationToken);
    Task<PlatformStatsDto> GetPlatformStats(CancellationToken cancellationToken);
}
