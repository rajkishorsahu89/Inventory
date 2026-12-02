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
            .Select(o => new OrganisationSecurityPolicyDto(o.RequireMfaForAllUsers, o.IpAllowlist))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task SetMfaRequirement(Guid organisationId, bool required, CancellationToken cancellationToken)
    {
        var organisation = await _db.Organisations.SingleOrDefaultAsync(o => o.Id == organisationId, cancellationToken)
            ?? throw new DomainException("Organisation not found.");

        organisation.SetMfaRequirement(required);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task SetIpAllowlist(Guid organisationId, string? cidrList, CancellationToken cancellationToken)
    {
        var organisation = await _db.Organisations.SingleOrDefaultAsync(o => o.Id == organisationId, cancellationToken)
            ?? throw new DomainException("Organisation not found.");

        organisation.SetIpAllowlist(cidrList);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetAllowedCidrs(Guid organisationId, CancellationToken cancellationToken)
    {
        var org = await _db.Organisations
            .AsNoTracking()
            .SingleOrDefaultAsync(o => o.Id == organisationId, cancellationToken);
        return org?.GetAllowedCidrs() ?? [];
    }
}
