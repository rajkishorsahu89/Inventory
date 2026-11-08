using ERP.BuildingBlocks.Domain;

namespace ERP.Platform.Email;

// A freely-named, admin-authored canned reply — distinct from EmailTemplate
// (which only overrides one of the fixed EmailTemplateCatalog codes for a
// system-triggered email). This is a library an admin builds up themselves
// and picks from when composing an ad hoc email (see Communication.Compose),
// same "Name/Subject/Body, nothing tying it to a business event" shape as
// Frappe's own general-purpose Email Template.
public class SavedEmailTemplate
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = null!;
    public string Category { get; private set; } = null!;
    public string Subject { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private SavedEmailTemplate()
    {
        // EF Core
    }

    public static SavedEmailTemplate Create(Guid tenantId, string name, string category, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name is required.");
        if (string.IsNullOrWhiteSpace(subject))
            throw new DomainException("Subject is required.");
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("Body is required.");

        var now = DateTimeOffset.UtcNow;
        return new SavedEmailTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim(),
            Subject = subject.Trim(),
            Body = body.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void Update(string name, string category, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name is required.");
        if (string.IsNullOrWhiteSpace(subject))
            throw new DomainException("Subject is required.");
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("Body is required.");

        Name = name.Trim();
        Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim();
        Subject = subject.Trim();
        Body = body.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
