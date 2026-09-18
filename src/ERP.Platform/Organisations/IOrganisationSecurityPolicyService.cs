namespace ERP.Platform.Organisations;

public record OrganisationSecurityPolicyDto(bool RequireMfaForAllUsers);

// Deliberately separate from IOrganisationProfileService (branding/display) and
// IOrganisationComplianceService (statutory identifiers) — same "genuinely
// different concern" split those two already made, applied to a third one:
// security policy.
public interface IOrganisationSecurityPolicyService
{
    Task<OrganisationSecurityPolicyDto?> Get(Guid organisationId, CancellationToken cancellationToken);

    Task SetMfaRequirement(Guid organisationId, bool required, CancellationToken cancellationToken);
}
