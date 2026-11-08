using ERP.BuildingBlocks.Domain;

namespace ERP.Platform.Announcements;

// An admin-authored broadcast post visible to everyone in the org — distinct
// from Notification, which is scoped to one recipient UserId. This has no
// UserId at all; every tenant user sees the same feed, filtered by TenantId
// instead. No edit/withdraw beyond an optional expiry: once published, an
// announcement is either still current (ExpiresOn is null or in the future) or
// it isn't, the same "no mutation after the fact" shape as ExitInterview.
public class Announcement
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Title { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public Guid PublishedByUserId { get; private set; }
    public DateTimeOffset PublishedAt { get; private set; }
    public DateOnly? ExpiresOn { get; private set; }

    private Announcement()
    {
        // EF Core
    }

    public void Update(string title, string body, DateOnly? expiresOn)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title is required.");
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("Body is required.");

        Title = title.Trim();
        Body = body.Trim();
        ExpiresOn = expiresOn;
    }

    public static Announcement Publish(Guid tenantId, string title, string body, Guid publishedByUserId, DateOnly? expiresOn)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title is required.");
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("Body is required.");
        if (expiresOn is not null && expiresOn < DateOnly.FromDateTime(DateTimeOffset.UtcNow.Date))
            throw new DomainException("Expiry date cannot be in the past.");

        return new Announcement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Title = title.Trim(),
            Body = body.Trim(),
            PublishedByUserId = publishedByUserId,
            PublishedAt = DateTimeOffset.UtcNow,
            ExpiresOn = expiresOn
        };
    }
}
