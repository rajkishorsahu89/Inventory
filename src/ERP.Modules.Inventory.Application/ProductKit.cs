using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Inventory.Application;

public class ProductKitLine : Entity
{
    public Guid KitProductId { get; private set; }
    public Guid ComponentProductId { get; private set; }
    public string ComponentProductName { get; private set; } = null!;
    public string ComponentSku { get; private set; } = null!;
    public int Qty { get; private set; }

    private ProductKitLine() { }

    public static ProductKitLine Create(Guid tenantId, Guid kitProductId, Guid componentId, string componentName, string componentSku, int qty)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, KitProductId = kitProductId,
            ComponentProductId = componentId, ComponentProductName = componentName.Trim(),
            ComponentSku = componentSku.Trim(), Qty = qty,
        };

    public void UpdateQty(int qty) => Qty = qty;
}
