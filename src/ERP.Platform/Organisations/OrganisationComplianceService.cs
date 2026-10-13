using ERP.BuildingBlocks.Domain;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Organisations;

public class OrganisationComplianceService : IOrganisationComplianceService
{
    private readonly PlatformDbContext _db;

    public OrganisationComplianceService(PlatformDbContext db)
    {
        _db = db;
    }

    public Task<OrganisationComplianceProfileDto?> Get(Guid organisationId, CancellationToken cancellationToken)
        => _db.Organisations
            .Where(o => o.Id == organisationId)
            .Select(o => new OrganisationComplianceProfileDto(o.Pan, o.Tan, o.RegisteredAddress, o.DefaultGstPct))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task Update(Guid organisationId, string? pan, string? tan, string? registeredAddress, decimal? defaultGstPct, CancellationToken cancellationToken)
    {
        var organisation = await _db.Organisations.SingleOrDefaultAsync(o => o.Id == organisationId, cancellationToken)
            ?? throw new DomainException("Organisation not found.");

        organisation.UpdateComplianceProfile(pan, tan, registeredAddress, defaultGstPct);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
