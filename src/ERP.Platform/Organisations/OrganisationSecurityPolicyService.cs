using ERP.BuildingBlocks.Domain;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Organisations;

public class OrganisationSecurityPolicyService : IOrganisationSecurityPolicyService
{
    private readonly PlatformDbContext _db;

    public OrganisationSecurityPolicyService(PlatformDbContext db)
    {
        _db = db;
    }

    public Task<OrganisationSecurityPolicyDto?> Get(Guid organisationId, CancellationToken cancellationToken)
        => _db.Organisations
            .Where(o => o.Id == organisationId)
            .Select(o => new OrganisationSecurityPolicyDto(o.RequireMfaForAllUsers))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task SetMfaRequirement(Guid organisationId, bool required, CancellationToken cancellationToken)
    {
        var organisation = await _db.Organisations.SingleOrDefaultAsync(o => o.Id == organisationId, cancellationToken)
            ?? throw new DomainException("Organisation not found.");

        organisation.SetMfaRequirement(required);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
