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
public class EmailAccount
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = null!;
    public string FromDisplayName { get; private set; } = null!;
    public bool IsDefaultOutgoing { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private EmailAccount()
    {
        // EF Core
    }

    public static EmailAccount Create(Guid tenantId, string name, string fromDisplayName, bool isDefaultOutgoing)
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
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void SetAsDefault() => IsDefaultOutgoing = true;

    public void ClearDefault() => IsDefaultOutgoing = false;
}
