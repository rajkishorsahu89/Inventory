using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Marketing;

public class MarketingTrackedLink : Entity
{
    public string OriginalUrl { get; private set; } = null!;
    public string ShortCode { get; private set; } = null!;
    public string? UtmSource { get; private set; }
    public string? UtmMedium { get; private set; }
    public string? UtmCampaign { get; private set; }
    public string? UtmTerm { get; private set; }
    public string? UtmContent { get; private set; }
    public int ClickCount { get; private set; }
    public int UniqueClicks { get; private set; }
    public DateTime? LastClickAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private MarketingTrackedLink() { }

    public static MarketingTrackedLink Create(Guid tenantId, string originalUrl, string shortCode,
        string? utmSource, string? utmMedium, string? utmCampaign, string? utmTerm, string? utmContent)
    {
        return new MarketingTrackedLink
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OriginalUrl = originalUrl,
            ShortCode = shortCode,
            UtmSource = utmSource,
            UtmMedium = utmMedium,
            UtmCampaign = utmCampaign,
            UtmTerm = utmTerm,
            UtmContent = utmContent,
            CreatedAt = DateTime.UtcNow,
        };
    }

    public void RecordClick(bool isUnique)
    {
        ClickCount++;
        if (isUnique) UniqueClicks++;
        LastClickAt = DateTime.UtcNow;
    }
}
