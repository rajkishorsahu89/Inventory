using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Inventory.Application;

public class SupplierProduct : Entity
{
    public Guid SupplierId { get; private set; }
    public string SupplierName { get; private set; } = null!;
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public string Sku { get; private set; } = null!;
    public string? SupplierSku { get; private set; }
    public decimal UnitPrice { get; private set; }
    public int LeadTimeDays { get; private set; }
    public bool IsPreferred { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private SupplierProduct() { }

    public static SupplierProduct Create(Guid tenantId, Guid supplierId, string supplierName,
        Guid productId, string productName, string sku,
        string? supplierSku, decimal unitPrice, int leadTimeDays, bool isPreferred)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId,
            SupplierId = supplierId, SupplierName = supplierName,
            ProductId = productId, ProductName = productName, Sku = sku,
            SupplierSku = supplierSku?.Trim(), UnitPrice = unitPrice,
            LeadTimeDays = leadTimeDays, IsPreferred = isPreferred,
            CreatedAt = DateTime.UtcNow,
        };

    public void Update(string? supplierSku, decimal unitPrice, int leadTimeDays, bool isPreferred)
    {
        SupplierSku = supplierSku?.Trim();
        UnitPrice = unitPrice;
        LeadTimeDays = leadTimeDays;
        IsPreferred = isPreferred;
    }

    public void SetPreferred(bool preferred) => IsPreferred = preferred;
}
