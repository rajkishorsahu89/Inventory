using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Inventory.Application;

public class ProductImage
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string Url { get; set; } = null!;
    public bool IsPrimary { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class Product : Entity
{
    public string Name { get; private set; } = null!;
    public string Sku { get; private set; } = null!;
    public string? Category { get; private set; }
    public string? Description { get; private set; }
    public decimal UnitPrice { get; private set; }
    public int ReorderLevel { get; private set; }
    public int CurrentStock { get; private set; }
    public string Unit { get; private set; } = null!;
    public string? HsnCode { get; private set; }
    public string? Barcode { get; private set; }
    public string? Location { get; private set; }
    public string? ImageUrl { get; private set; }
    public decimal TaxRatePercent { get; private set; }
    public string CostingMethod { get; private set; } = "Average";
    public bool IsKit { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Product() { }

    public static Product Create(Guid tenantId, string name, string sku, string? category, string? description, decimal unitPrice, int reorderLevel, string unit, string? hsnCode = null, string? barcode = null, string? location = null, decimal taxRatePercent = 0m)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Name is required.");
        if (string.IsNullOrWhiteSpace(sku)) throw new InvalidOperationException("SKU is required.");
        return new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            Sku = sku.Trim().ToUpperInvariant(),
            Category = category?.Trim(),
            Description = description?.Trim(),
            UnitPrice = unitPrice,
            ReorderLevel = reorderLevel,
            CurrentStock = 0,
            Unit = unit.Trim(),
            HsnCode = hsnCode?.Trim(),
            Barcode = barcode?.Trim(),
            Location = location?.Trim(),
            TaxRatePercent = taxRatePercent,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
    }

    public void Update(string name, string? category, string? description, decimal unitPrice, int reorderLevel, string unit, string? hsnCode = null, string? barcode = null, string? location = null, decimal taxRatePercent = 0m, string costingMethod = "Average", bool isKit = false)
    {
        Name = name.Trim();
        Category = category?.Trim();
        Description = description?.Trim();
        UnitPrice = unitPrice;
        ReorderLevel = reorderLevel;
        Unit = unit.Trim();
        HsnCode = hsnCode?.Trim();
        Barcode = barcode?.Trim();
        Location = location?.Trim();
        TaxRatePercent = taxRatePercent;
        CostingMethod = costingMethod;
        IsKit = isKit;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AdjustStock(int delta)
    {
        CurrentStock = Math.Max(0, CurrentStock + delta);
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetActive(bool active)
    {
        IsActive = active;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetImageUrl(string? imageUrl)
    {
        ImageUrl = imageUrl;
        UpdatedAt = DateTime.UtcNow;
    }
}
