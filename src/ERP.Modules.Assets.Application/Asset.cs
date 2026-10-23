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
    public DateTime? WarrantyExpiry { get; private set; }
    public string? InsurancePolicyNumber { get; private set; }
    public DateTime? InsuranceExpiry { get; private set; }
    public Guid? HrAssetId { get; private set; }
    public DateTime? LastWarrantyAlertSentAt { get; private set; }
    public DateTime? LastInsuranceAlertSentAt { get; private set; }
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
        string? notes,
        DateTime? warrantyExpiry = null,
        string? insurancePolicyNumber = null,
        DateTime? insuranceExpiry = null,
        Guid? hrAssetId = null)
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
            WarrantyExpiry = warrantyExpiry,
            InsurancePolicyNumber = insurancePolicyNumber?.Trim(),
            InsuranceExpiry = insuranceExpiry,
            HrAssetId = hrAssetId,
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
        string? notes,
        DateTime? warrantyExpiry = null,
        string? insurancePolicyNumber = null,
        DateTime? insuranceExpiry = null,
        Guid? hrAssetId = null)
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
        WarrantyExpiry = warrantyExpiry;
        InsurancePolicyNumber = insurancePolicyNumber?.Trim();
        InsuranceExpiry = insuranceExpiry;
        HrAssetId = hrAssetId;
    }

    public string? DisposalReason { get; private set; }
    public decimal? DisposalProceeds { get; private set; }
    public DateTime? DisposedAt { get; private set; }

    public void SyncAssignedTo(string? assignedTo) => AssignedTo = assignedTo?.Trim();
    public void RecordWarrantyAlertSent() => LastWarrantyAlertSentAt = DateTime.UtcNow;
    public void RecordInsuranceAlertSent() => LastInsuranceAlertSentAt = DateTime.UtcNow;

    public void Dispose(DateTime disposedAt, decimal? proceeds, string? reason)
    {
        Status = "Disposed";
        DisposedAt = disposedAt;
        DisposalProceeds = proceeds;
        DisposalReason = reason?.Trim();
    }

    public void ApplyDepreciation(decimal amount)
    {
        CurrentValue = Math.Max(0, CurrentValue - amount);
    }

    public void Revalue(decimal newValue)
    {
        if (newValue < 0) throw new ArgumentOutOfRangeException(nameof(newValue), "New value cannot be negative.");
        CurrentValue = Math.Round(newValue, 2);
    }
}

public class AssetMaintenance : Entity
{
    public Guid AssetId { get; private set; }
    public DateTime MaintenanceDate { get; private set; }
    public string Description { get; private set; } = null!;
    public string? Vendor { get; private set; }
    public decimal Cost { get; private set; }
    public string Status { get; private set; } = "Scheduled"; // Scheduled / InProgress / Completed
    public DateTime? ResolvedDate { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private AssetMaintenance() { }

    public static AssetMaintenance Create(Guid tenantId, Guid assetId, DateTime date, string description,
        string? vendor, decimal cost, string status, string? notes)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            AssetId = assetId,
            MaintenanceDate = date,
            Description = description.Trim(),
            Vendor = vendor?.Trim(),
            Cost = cost,
            Status = status,
            Notes = notes?.Trim(),
            CreatedAt = DateTime.UtcNow,
        };

    public void Update(DateTime date, string description, string? vendor, decimal cost, string status, string? notes)
    {
        MaintenanceDate = date;
        Description = description.Trim();
        Vendor = vendor?.Trim();
        Cost = cost;
        Status = status;
        Notes = notes?.Trim();
    }

    public void Complete(DateTime resolvedDate)
    {
        Status = "Completed";
        ResolvedDate = resolvedDate;
    }
}

public class AssetAssignmentHistory : Entity
{
    public Guid AssetId { get; private set; }
    public string? AssignedTo { get; private set; }
    public DateTime AssignedAt { get; private set; }
    public DateTime? ReturnedAt { get; private set; }

    private AssetAssignmentHistory() { }

    public static AssetAssignmentHistory Create(Guid tenantId, Guid assetId, string? assignedTo, DateTime assignedAt)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            AssetId = assetId,
            AssignedTo = assignedTo?.Trim(),
            AssignedAt = assignedAt,
        };

    public void Close(DateTime returnedAt) => ReturnedAt = returnedAt;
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
