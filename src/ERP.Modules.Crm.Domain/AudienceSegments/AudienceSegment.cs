using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.AudienceSegments;

public class AudienceSegment : Entity
{
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = "";
    public int MemberCount { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private AudienceSegment() { }

    public static AudienceSegment Create(Guid tenantId, string name, string description = "")
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Segment name is required.");

        return new AudienceSegment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            Description = description.Trim(),
            MemberCount = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
    }

    public void Update(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Segment name is required.");
        Name = name.Trim();
        Description = description.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetMemberCount(int count)
    {
        MemberCount = count;
        UpdatedAt = DateTime.UtcNow;
    }
}
