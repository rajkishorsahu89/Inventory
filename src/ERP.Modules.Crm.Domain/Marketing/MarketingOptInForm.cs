using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Marketing;

public class MarketingOptInForm : Entity
{
    public string Name { get; private set; } = null!;
    public string FieldsJson { get; private set; } = "[]";
    public Guid? TargetSegmentId { get; private set; }
    public int SubmissionsCount { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string EmbedToken { get; private set; } = null!;

    private MarketingOptInForm() { }

    public static MarketingOptInForm Create(Guid tenantId, string name, string fieldsJson, Guid? targetSegmentId)
    {
        return new MarketingOptInForm
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name,
            FieldsJson = fieldsJson,
            TargetSegmentId = targetSegmentId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            EmbedToken = Guid.NewGuid().ToString("N"),
        };
    }

    public void RecordSubmission() => SubmissionsCount++;
    public void SetActive(bool active) => IsActive = active;
    public void UpdateFields(string fieldsJson) => FieldsJson = fieldsJson;
}
