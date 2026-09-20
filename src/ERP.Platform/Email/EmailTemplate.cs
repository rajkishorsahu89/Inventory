using ERP.BuildingBlocks.Domain;

namespace ERP.Platform.Email;

// A tenant's customization of one of the fixed system email codes in
// EmailTemplateCatalog — same "defaults filled in, only overrides stored"
// shape as NotificationPreference/ReimbursementPolicy: a tenant that never
// visits the Email Templates page has zero rows here, and every system email
// still sends using the catalog's hardcoded default content.
public class EmailTemplate
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = null!;
    public string Subject { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public DateTimeOffset UpdatedAt { get; private set; }

    private EmailTemplate()
    {
        // EF Core
    }

    public static EmailTemplate Create(Guid tenantId, string code, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(subject))
            throw new DomainException("Subject is required.");
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("Body is required.");

        return new EmailTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Code = code,
            Subject = subject.Trim(),
            Body = body.Trim(),
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public void UpdateContent(string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(subject))
            throw new DomainException("Subject is required.");
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("Body is required.");

        Subject = subject.Trim();
        Body = body.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
