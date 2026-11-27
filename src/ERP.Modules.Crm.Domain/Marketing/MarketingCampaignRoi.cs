using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Marketing;

public class MarketingCampaignRoi : Entity
{
    public Guid CampaignId { get; private set; }
    public decimal RevenueGoal { get; private set; }
    public decimal ActualRevenue { get; private set; }
    public string Currency { get; private set; } = "INR";

    private MarketingCampaignRoi() { }

    public static MarketingCampaignRoi Create(Guid tenantId, Guid campaignId, decimal revenueGoal, string currency = "INR")
    {
        return new MarketingCampaignRoi
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CampaignId = campaignId,
            RevenueGoal = revenueGoal,
            Currency = currency,
        };
    }

    public void UpdateActualRevenue(decimal actual) => ActualRevenue = actual;
    public void UpdateGoal(decimal goal) => RevenueGoal = goal;
}
