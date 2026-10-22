namespace ERP.Platform.Organisations;

public record OrganisationProfileDto(string Name, string? LogoUrl, string? Timezone, string? Locale, string? Currency);

// Read/write access to an org's own branding/display settings — deliberately
// separate from IOrganisationComplianceService (PAN/TAN/registered address):
// genuinely different concern (display settings vs. statutory compliance data)
// with the same shape of reasoning that already split those two apart.
public interface IOrganisationProfileService
{
    Task<OrganisationProfileDto?> Get(Guid organisationId, CancellationToken cancellationToken);

    Task Update(Guid organisationId, string name, string? logoUrl, string? timezone, string? locale, string? currency, CancellationToken cancellationToken);
}
