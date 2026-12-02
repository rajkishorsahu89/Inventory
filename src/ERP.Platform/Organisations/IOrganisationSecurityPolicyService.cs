namespace ERP.Platform.Organisations;

public record OrganisationSecurityPolicyDto(bool RequireMfaForAllUsers, string? IpAllowlist);

public interface IOrganisationSecurityPolicyService
{
    Task<OrganisationSecurityPolicyDto?> Get(Guid organisationId, CancellationToken cancellationToken);

    Task SetMfaRequirement(Guid organisationId, bool required, CancellationToken cancellationToken);

    Task SetIpAllowlist(Guid organisationId, string? cidrList, CancellationToken cancellationToken);

    // Returns the parsed CIDR list for the given org; empty list = no restriction.
    Task<IReadOnlyList<string>> GetAllowedCidrs(Guid organisationId, CancellationToken cancellationToken);
}
