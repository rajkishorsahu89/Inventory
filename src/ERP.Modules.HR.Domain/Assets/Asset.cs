using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Assets;

// A company-owned item (laptop, ID card, SIM, monitor, ...) that can be issued to
// an employee and later returned — one row per physical item, reissued to a new
// employee after each return rather than duplicated. Only the current
// issuance is tracked (no separate history-of-past-holders entity), the same
// "smaller, sufficient" scope as Employee.AssignShift — offboarding reconciliation
// only needs "what does this employee currently hold", not who held it before them.
public class Asset : Entity
{
    public string AssetTag { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public AssetCategory Category { get; private set; }
    public string? SerialNumber { get; private set; }
    public AssetCondition Condition { get; private set; }
    public AssetStatus Status { get; private set; }
    public Guid? CurrentEmployeeId { get; private set; }
    public DateTimeOffset? IssuedAt { get; private set; }
    public DateTimeOffset? AcknowledgedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Asset()
    {
        // EF Core
    }

    public static Asset Create(
        Guid tenantId, string assetTag, string name, AssetCategory category, string? serialNumber, AssetCondition condition)
    {
        if (string.IsNullOrWhiteSpace(assetTag))
            throw new DomainException("Asset tag is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Asset name is required.");

        return new Asset
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            AssetTag = assetTag.Trim(),
            Name = name.Trim(),
            Category = category,
            SerialNumber = string.IsNullOrWhiteSpace(serialNumber) ? null : serialNumber.Trim(),
            Condition = condition,
            Status = AssetStatus.Available,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Issue(Guid employeeId)
    {
        if (Status != AssetStatus.Available)
            throw new DomainException($"This asset is not available to issue — it is currently {Status.ToString().ToLowerInvariant()}.");

        CurrentEmployeeId = employeeId;
        Status = AssetStatus.Issued;
        IssuedAt = DateTimeOffset.UtcNow;
    }

    public void Acknowledge(Guid employeeId)
    {
        if (Status != AssetStatus.Issued || CurrentEmployeeId != employeeId)
            throw new DomainException("You can only acknowledge an asset currently issued to you.");

        AcknowledgedAt = DateTimeOffset.UtcNow;
    }

    public void Return(AssetCondition conditionOnReturn)
    {
        if (Status != AssetStatus.Issued)
            throw new DomainException("This asset is not currently issued to anyone.");

        CurrentEmployeeId = null;
        IssuedAt = null;
        // A damaged return must not go straight back into the available pool — it needs to be
        // consciously resolved (repaired or retired) before it can be issued to anyone else.
        Status = conditionOnReturn == AssetCondition.Damaged ? AssetStatus.Damaged : AssetStatus.Available;
        Condition = conditionOnReturn;
    }

    public void MarkRepaired()
    {
        if (Status != AssetStatus.Damaged)
            throw new DomainException("Only a damaged asset can be marked as repaired.");

        Status = AssetStatus.Available;
        Condition = AssetCondition.Good;
    }

    public void Retire()
    {
        if (Status == AssetStatus.Issued)
            throw new DomainException("Return this asset before retiring it.");

        Status = AssetStatus.Retired;
    }
}
