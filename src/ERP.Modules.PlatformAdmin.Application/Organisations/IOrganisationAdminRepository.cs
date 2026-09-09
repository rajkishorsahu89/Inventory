using ERP.Platform.Entitlement;

namespace ERP.Modules.PlatformAdmin.Application.Organisations;

public interface IOrganisationAdminRepository
{
    Task<bool> OrganisationExists(Guid organisationId, CancellationToken cancellationToken);
    Task<OrganisationModule?> GetModule(Guid organisationId, string moduleCode, CancellationToken cancellationToken);
    Task AddModule(OrganisationModule module, CancellationToken cancellationToken);
    Task SaveChanges(CancellationToken cancellationToken);
}
