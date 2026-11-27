using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Marketing;

public class MarketingQrCode : Entity
{
    public string Name { get; private set; } = null!;
    public string WhatsappNumber { get; private set; } = null!;
    public string? PrefillText { get; private set; }
    public string TargetUrl { get; private set; } = null!;
    public Guid? TargetSegmentId { get; private set; }
    public int ScansCount { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private MarketingQrCode() { }

    public static MarketingQrCode Create(Guid tenantId, string name, string whatsappNumber, string? prefillText, string targetUrl, Guid? targetSegmentId)
    {
        return new MarketingQrCode
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name,
            WhatsappNumber = whatsappNumber,
            PrefillText = prefillText,
            TargetUrl = targetUrl,
            TargetSegmentId = targetSegmentId,
            CreatedAt = DateTime.UtcNow,
        };
    }

    public void RecordScan() => ScansCount++;
}
