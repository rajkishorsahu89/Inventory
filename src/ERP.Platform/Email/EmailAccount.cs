using ERP.BuildingBlocks.Domain;

namespace ERP.Platform.Email;

// Tenant-level sender identity metadata — Name plus a display name that fills
// the {{SenderName}} placeholder available to EmailTemplate content (see
// EmailTemplateService.Render). Deliberately NOT wired to change the actual
// outbound transport: this ERP sends through one shared, domain-verified Azure
// Communication Services sender across every tenant, so a tenant can't get its
// own real "From" address without separate per-tenant domain verification
// infrastructure this repo doesn't have. What this gives an admin today is a
// place to set the name system emails sign off as, not a full mail-server
// account — same "placeholder for the real thing" honesty as PlanCatalog's
// own comment about itself.
//
// Service/Domain/EnableIncoming/EnableOutgoing are captured but currently
// inert — data-model groundwork for real per-account sending/receiving later,
// same shape a full mail-account record will need. Deliberately no password
// or credential field: capturing a secret this repo can't yet protect or use
// would be worse than not asking for it.
public class EmailAccount
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = null!;
    public string FromDisplayName { get; private set; } = null!;
    public bool IsDefaultOutgoing { get; private set; }
    public string? Service { get; private set; }
    public string? Domain { get; private set; }
    public bool EnableIncoming { get; private set; }
    public bool EnableOutgoing { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private EmailAccount()
    {
        // EF Core
    }

    public static EmailAccount Create(
        Guid tenantId, string name, string fromDisplayName, bool isDefaultOutgoing,
        string? service, string? domain, bool enableIncoming, bool enableOutgoing)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name is required.");
        if (string.IsNullOrWhiteSpace(fromDisplayName))
            throw new DomainException("From display name is required.");

        return new EmailAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            FromDisplayName = fromDisplayName.Trim(),
            IsDefaultOutgoing = isDefaultOutgoing,
            Service = string.IsNullOrWhiteSpace(service) ? null : service.Trim(),
            Domain = string.IsNullOrWhiteSpace(domain) ? null : domain.Trim(),
            EnableIncoming = enableIncoming,
            EnableOutgoing = enableOutgoing,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Update(string name, string fromDisplayName, string? service, string? domain, bool enableIncoming, bool enableOutgoing)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name is required.");
        if (string.IsNullOrWhiteSpace(fromDisplayName))
            throw new DomainException("From display name is required.");

        Name = name.Trim();
        FromDisplayName = fromDisplayName.Trim();
        Service = string.IsNullOrWhiteSpace(service) ? null : service.Trim();
        Domain = string.IsNullOrWhiteSpace(domain) ? null : domain.Trim();
        EnableIncoming = enableIncoming;
        EnableOutgoing = enableOutgoing;
    }

    public void SetAsDefault() => IsDefaultOutgoing = true;

    public void ClearDefault() => IsDefaultOutgoing = false;
}
