using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Marketing;

public enum AbTestStatus { Draft, Running, Completed }

public class MarketingAbTest : Entity
{
    public string Name { get; private set; } = null!;
    public AbTestStatus Status { get; private set; }
    public int SplitPercent { get; private set; }
    public string WinnerCriteria { get; private set; } = "DeliveryRate";
    public DateTime CreatedAt { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public Guid? WinnerId { get; private set; }

    public ICollection<MarketingAbTestVariant> Variants { get; private set; } = new List<MarketingAbTestVariant>();

    private MarketingAbTest() { }

    public static MarketingAbTest Create(Guid tenantId, string name, int splitPercent, string winnerCriteria)
    {
        return new MarketingAbTest
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name,
            Status = AbTestStatus.Draft,
            SplitPercent = splitPercent,
            WinnerCriteria = winnerCriteria,
            CreatedAt = DateTime.UtcNow,
        };
    }

    public void Start() { Status = AbTestStatus.Running; StartedAt = DateTime.UtcNow; }

    public void PickWinner(Guid variantId)
    {
        WinnerId = variantId;
        Status = AbTestStatus.Completed;
        EndedAt = DateTime.UtcNow;
    }
}

public class MarketingAbTestVariant : Entity
{
    public Guid AbTestId { get; private set; }
    public string Label { get; private set; } = null!;
    public Guid TemplateId { get; private set; }
    public string TemplateName { get; private set; } = null!;
    public int SentCount { get; private set; }
    public int DeliveredCount { get; private set; }
    public int ClickCount { get; private set; }

    private MarketingAbTestVariant() { }

    public static MarketingAbTestVariant Create(Guid tenantId, Guid abTestId, string label, Guid templateId, string templateName)
    {
        return new MarketingAbTestVariant
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            AbTestId = abTestId,
            Label = label,
            TemplateId = templateId,
            TemplateName = templateName,
        };
    }

    public void RecordSent() => SentCount++;
    public void RecordDelivered() => DeliveredCount++;
    public void RecordClick() => ClickCount++;
}
