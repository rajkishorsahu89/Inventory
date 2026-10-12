using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Assets.Application;

public class Asset : Entity
{
    public string AssetCode { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Category { get; private set; }
    public DateTime PurchaseDate { get; private set; }
    public decimal PurchaseCost { get; private set; }
    public int UsefulLifeYears { get; private set; }
    public string DepreciationMethod { get; private set; } = null!; // StraightLine / DecliningBalance
    public decimal CurrentValue { get; private set; }
    public string? Location { get; private set; }
    public string? AssignedTo { get; private set; }
    public string Status { get; private set; } = "Active"; // Active / Disposed / UnderMaintenance
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Asset() { }

    public static Asset Create(
        Guid tenantId,
        string assetCode,
        string name,
        string? category,
        DateTime purchaseDate,
        decimal purchaseCost,
        int usefulLifeYears,
        string depreciationMethod,
        string? location,
        string? assignedTo,
        string? notes)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            AssetCode = assetCode,
            Name = name.Trim(),
            Category = category?.Trim(),
            PurchaseDate = purchaseDate,
            PurchaseCost = purchaseCost,
            UsefulLifeYears = usefulLifeYears,
            DepreciationMethod = depreciationMethod,
            CurrentValue = purchaseCost,
            Location = location?.Trim(),
            AssignedTo = assignedTo?.Trim(),
            Notes = notes?.Trim(),
            CreatedAt = DateTime.UtcNow,
        };

    public void Update(
        string name,
        string? category,
        DateTime purchaseDate,
        decimal purchaseCost,
        int usefulLifeYears,
        string depreciationMethod,
        string? location,
        string? assignedTo,
        string status,
        string? notes)
    {
        Name = name.Trim();
        Category = category?.Trim();
        PurchaseDate = purchaseDate;
        PurchaseCost = purchaseCost;
        UsefulLifeYears = usefulLifeYears;
        DepreciationMethod = depreciationMethod;
        Location = location?.Trim();
        AssignedTo = assignedTo?.Trim();
        Status = status;
        Notes = notes?.Trim();
    }

    public void Dispose() => Status = "Disposed";

    public void ApplyDepreciation(decimal amount)
    {
        CurrentValue = Math.Max(0, CurrentValue - amount);
    }
}

public class AssetDepreciation : Entity
{
    public Guid AssetId { get; private set; }
    public int PeriodYear { get; private set; }
    public int PeriodMonth { get; private set; }
    public decimal Amount { get; private set; }
    public decimal ClosingValue { get; private set; }
    public string? Notes { get; private set; }
    public DateTime RecordedAt { get; private set; }

    private AssetDepreciation() { }

    public static AssetDepreciation Create(
        Guid tenantId,
        Guid assetId,
        int periodYear,
        int periodMonth,
        decimal amount,
        decimal closingValue,
        string? notes)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            AssetId = assetId,
            PeriodYear = periodYear,
            PeriodMonth = periodMonth,
            Amount = amount,
            ClosingValue = closingValue,
            Notes = notes?.Trim(),
            RecordedAt = DateTime.UtcNow,
        };
}
