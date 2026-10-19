using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Production.Application;

public class BillOfMaterials : Entity
{
    public string BomNumber { get; private set; } = null!;
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public decimal OutputQty { get; private set; }
    public string Unit { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }
    public List<BomLine> Lines { get; private set; } = [];

    private BillOfMaterials() { }

    public static BillOfMaterials Create(Guid tenantId, string bomNumber, Guid productId, string productName, decimal outputQty, string unit)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, BomNumber = bomNumber,
            ProductId = productId, ProductName = productName.Trim(),
            OutputQty = outputQty, Unit = unit.Trim(), IsActive = true, CreatedAt = DateTime.UtcNow,
        };

    public void AddLine(Guid componentProductId, string componentName, decimal qty, string unit, string? notes)
        => Lines.Add(BomLine.Create(TenantId, Id, componentProductId, componentName, qty, unit, notes));

    public void Update(Guid productId, string productName, decimal outputQty, string unit)
    {
        ProductId = productId;
        ProductName = productName.Trim();
        OutputQty = outputQty;
        Unit = unit.Trim();
    }

    public void ClearLines() => Lines.Clear();

    public void Toggle() => IsActive = !IsActive;
}

public class BomLine : Entity
{
    public Guid BomId { get; private set; }
    public Guid ComponentProductId { get; private set; }
    public string ComponentName { get; private set; } = null!;
    public decimal Qty { get; private set; }
    public string Unit { get; private set; } = null!;
    public string? Notes { get; private set; }

    private BomLine() { }

    public static BomLine Create(Guid tenantId, Guid bomId, Guid componentProductId, string componentName, decimal qty, string unit, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, BomId = bomId,
            ComponentProductId = componentProductId, ComponentName = componentName.Trim(),
            Qty = qty, Unit = unit.Trim(), Notes = notes?.Trim(),
        };
}
