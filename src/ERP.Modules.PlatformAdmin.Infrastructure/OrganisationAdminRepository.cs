using ERP.Modules.PlatformAdmin.Application.Organisations;
using ERP.Platform.Entitlement;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.PlatformAdmin.Infrastructure;

public class OrganisationAdminRepository : IOrganisationAdminRepository
{
    private readonly PlatformDbContext _db;

    public OrganisationAdminRepository(PlatformDbContext db)
    {
        _db = db;
    }

    public Task<bool> OrganisationExists(Guid organisationId, CancellationToken cancellationToken)
        => _db.Organisations.AnyAsync(o => o.Id == organisationId, cancellationToken);

    public Task<OrganisationModule?> GetModule(Guid organisationId, string moduleCode, CancellationToken cancellationToken)
        => _db.OrganisationModules.SingleOrDefaultAsync(
            m => m.OrganisationId == organisationId && m.ModuleCode == moduleCode, cancellationToken);

    public Task AddModule(OrganisationModule module, CancellationToken cancellationToken)
    {
        _db.OrganisationModules.Add(module);
        return Task.CompletedTask;
    }

    public Task SaveChanges(CancellationToken cancellationToken)
        => _db.SaveChangesAsync(cancellationToken);
}
