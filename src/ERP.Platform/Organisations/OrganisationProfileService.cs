using ERP.BuildingBlocks.Domain;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Organisations;

public class OrganisationProfileService : IOrganisationProfileService
{
    private readonly PlatformDbContext _db;

    public OrganisationProfileService(PlatformDbContext db)
    {
        _db = db;
    }

    public Task<OrganisationProfileDto?> Get(Guid organisationId, CancellationToken cancellationToken)
        => _db.Organisations
            .Where(o => o.Id == organisationId)
            .Select(o => new OrganisationProfileDto(o.Name, o.LogoUrl, o.Timezone, o.Locale))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task Update(Guid organisationId, string name, string? logoUrl, string? timezone, string? locale, CancellationToken cancellationToken)
    {
        var organisation = await _db.Organisations.SingleOrDefaultAsync(o => o.Id == organisationId, cancellationToken)
            ?? throw new DomainException("Organisation not found.");

        organisation.UpdateProfile(name, logoUrl, timezone, locale);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
