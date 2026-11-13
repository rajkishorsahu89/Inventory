using System.Text.Json;

namespace ERP.Modules.Inventory.Application;

public class ProductVariantGroup
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    // JSON array: ["Size","Color"]
    public string AttributeNamesJson { get; private set; } = "[]";
    public DateTime CreatedAt { get; private set; }

    private readonly List<ProductVariant> _variants = [];
    public IReadOnlyList<ProductVariant> Variants => _variants.AsReadOnly();

    private ProductVariantGroup() { }

    public static ProductVariantGroup Create(Guid tenantId, Guid productId, string productName, IEnumerable<string> attributeNames)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductId = productId,
            ProductName = productName.Trim(),
            AttributeNamesJson = JsonSerializer.Serialize(attributeNames.Select(a => a.Trim()).ToArray()),
            CreatedAt = DateTime.UtcNow,
        };

    public string[] GetAttributeNames()
        => JsonSerializer.Deserialize<string[]>(AttributeNamesJson) ?? [];

    public void UpdateAttributeNames(IEnumerable<string> names)
        => AttributeNamesJson = JsonSerializer.Serialize(names.Select(a => a.Trim()).ToArray());
}

public class ProductVariant
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid GroupId { get; private set; }
    public Guid ProductId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    // JSON object: {"Size":"Small","Color":"Red"}
    public string AttributeValuesJson { get; private set; } = "{}";
    public decimal? UnitPrice { get; private set; }
    public int CurrentStock { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private ProductVariant() { }

    public static ProductVariant Create(Guid tenantId, Guid groupId, Guid productId, string sku,
        Dictionary<string, string> attributeValues, decimal? unitPrice)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            GroupId = groupId,
            ProductId = productId,
            Sku = sku.Trim().ToUpperInvariant(),
            AttributeValuesJson = JsonSerializer.Serialize(attributeValues),
            UnitPrice = unitPrice,
            CurrentStock = 0,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };

    public Dictionary<string, string> GetAttributeValues()
        => JsonSerializer.Deserialize<Dictionary<string, string>>(AttributeValuesJson) ?? [];

    public void Update(string sku, decimal? unitPrice, bool isActive)
    {
        Sku = sku.Trim().ToUpperInvariant();
        UnitPrice = unitPrice;
        IsActive = isActive;
    }

    public void UpdateAttributeValues(Dictionary<string, string> attributeValues)
        => AttributeValuesJson = JsonSerializer.Serialize(attributeValues);

    public void AdjustStock(int delta) => CurrentStock = Math.Max(0, CurrentStock + delta);
}
