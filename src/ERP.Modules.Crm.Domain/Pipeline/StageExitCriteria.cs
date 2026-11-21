using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Pipeline;

// Checklist items a salesperson must acknowledge before moving an opportunity
// to the next pipeline stage. Each item belongs to one stage (e.g. "Proposal")
// and says whether it is required (blocks advance) or advisory (shown but not
// enforced). Configured per tenant via the pipeline settings endpoint.
public class StageExitCriteria : Entity
{
    public string Stage { get; private set; } = null!;
    public string ItemText { get; private set; } = null!;
    public bool IsRequired { get; private set; }
    public int SortOrder { get; private set; }

    private StageExitCriteria() { }

    public static StageExitCriteria Create(Guid tenantId, string stage, string itemText, bool isRequired, int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(stage)) throw new DomainException("Stage is required.");
        if (string.IsNullOrWhiteSpace(itemText)) throw new DomainException("Item text is required.");
        return new StageExitCriteria
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Stage = stage.Trim(),
            ItemText = itemText.Trim(),
            IsRequired = isRequired,
            SortOrder = sortOrder
        };
    }
}
