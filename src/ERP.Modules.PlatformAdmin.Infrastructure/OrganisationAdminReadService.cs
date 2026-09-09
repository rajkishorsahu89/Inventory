using ERP.Modules.PlatformAdmin.Application.Organisations;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.PlatformAdmin.Infrastructure;

public class OrganisationAdminReadService : IOrganisationAdminReadService
{
    private readonly PlatformDbContext _db;

    public OrganisationAdminReadService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<OrganisationSummaryDto>> ListOrganisations(CancellationToken cancellationToken)
        => await _db.Organisations
            .AsNoTracking()
            .Select(o => new OrganisationSummaryDto(
                o.Id,
                o.Name,
                o.CreatedAt,
                _db.OrganisationModules.Count(m => m.OrganisationId == o.Id && m.IsActive)))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ModuleEntitlementDto>> GetEntitlements(Guid organisationId, CancellationToken cancellationToken)
        => await _db.OrganisationModules
            .AsNoTracking()
            .Where(m => m.OrganisationId == organisationId)
            .Select(m => new ModuleEntitlementDto(m.ModuleCode, m.IsActive))
            .ToListAsync(cancellationToken);
}
