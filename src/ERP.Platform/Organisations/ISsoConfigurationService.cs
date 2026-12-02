namespace ERP.Platform.Organisations;

// Client secret is NOT included in the DTO — it must never be sent to the browser.
public record SsoConfigurationDto(
    Guid Id,
    string Provider,
    string ClientId,
    string? AadTenantId,
    string? AllowedDomains,
    bool IsEnabled);

public interface ISsoConfigurationService
{
    Task<IReadOnlyList<SsoConfigurationDto>> GetForOrg(Guid organisationId, CancellationToken ct);

    // Returns the first enabled config whose AllowedDomains includes the given
    // email domain (or whose AllowedDomains is blank, meaning all domains).
    Task<SsoConfiguration?> FindForDomain(string emailDomain, CancellationToken ct);

    Task<SsoConfigurationDto> Upsert(
        Guid organisationId, string provider, string clientId, string clientSecret,
        string? aadTenantId, string? allowedDomains, bool isEnabled,
        CancellationToken ct);

    Task Delete(Guid organisationId, string provider, CancellationToken ct);
}
