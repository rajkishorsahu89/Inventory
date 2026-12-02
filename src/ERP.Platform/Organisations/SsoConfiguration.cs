using ERP.BuildingBlocks.Domain;

namespace ERP.Platform.Organisations;

// Per-org SSO provider configuration. Only one record per org per provider is
// allowed. The ClientSecret is stored in plaintext here — in a production
// system you would encrypt it at rest or use a secrets-manager reference, but
// that's outside the scope of this MVP.
public class SsoConfiguration
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }

    // "google" or "microsoft"
    public string Provider { get; private set; } = null!;

    public string ClientId { get; private set; } = null!;
    public string ClientSecret { get; private set; } = null!;

    // Microsoft Entra ID tenant (directory) ID — only required for the
    // "microsoft" provider; ignored for Google.
    public string? AadTenantId { get; private set; }

    // Comma-separated list of email domains whose users may use this SSO config
    // (e.g. "acme.com,acme.co.uk"). Blank means all domains are accepted.
    public string? AllowedDomains { get; private set; }

    public bool IsEnabled { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private SsoConfiguration() { }

    public static SsoConfiguration Create(
        Guid organisationId, string provider, string clientId, string clientSecret,
        string? aadTenantId, string? allowedDomains)
    {
        if (provider is not ("google" or "microsoft"))
            throw new DomainException("Provider must be 'google' or 'microsoft'.");

        return new SsoConfiguration
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            Provider = provider,
            ClientId = clientId.Trim(),
            ClientSecret = clientSecret.Trim(),
            AadTenantId = aadTenantId?.Trim(),
            AllowedDomains = allowedDomains?.Trim(),
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Update(string clientId, string clientSecret, string? aadTenantId, string? allowedDomains, bool isEnabled)
    {
        ClientId = clientId.Trim();
        ClientSecret = clientSecret.Trim();
        AadTenantId = aadTenantId?.Trim();
        AllowedDomains = allowedDomains?.Trim();
        IsEnabled = isEnabled;
    }

    public IReadOnlyList<string> GetAllowedDomainList()
        => string.IsNullOrWhiteSpace(AllowedDomains)
            ? []
            : AllowedDomains.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList()
                .AsReadOnly();
}
