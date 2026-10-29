namespace ERP.Platform.Organisations;

public record OrganisationProfileDto(string Name, string? LogoUrl, string? Timezone, string? Locale, string? Currency,
    string? Phone, string? Email, string? Website);

public interface IOrganisationProfileService
{
    Task<OrganisationProfileDto?> Get(Guid organisationId, CancellationToken cancellationToken);

    Task Update(Guid organisationId, string name, string? logoUrl, string? timezone, string? locale, string? currency,
        string? phone, string? email, string? website, CancellationToken cancellationToken);
}
