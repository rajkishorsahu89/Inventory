namespace ERP.Modules.PlatformAdmin.Application.Organisations;

// Deliberately cross-tenant (§10.2) — the only read port in the system allowed to
// see every Organisation at once. Backed by PlatformDbContext directly, which has
// no tenant query filter to begin with (Organisation/OrganisationModule ARE the
// tenant registry, so filtering them by "current tenant" would be circular).
public interface IOrganisationAdminReadService
{
    Task<IReadOnlyList<OrganisationSummaryDto>> ListOrganisations(CancellationToken cancellationToken);
    Task<IReadOnlyList<ModuleEntitlementDto>> GetEntitlements(Guid organisationId, CancellationToken cancellationToken);
}
