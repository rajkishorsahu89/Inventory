using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Purchasing.Application;

public class GoodsReceiptNote : Entity
{
    public string GrnNumber { get; private set; } = null!;
    public Guid PurchaseOrderId { get; private set; }
    public string PoNumber { get; private set; } = null!;
    public Guid SupplierId { get; private set; }
    public string SupplierName { get; private set; } = null!;
    public DateTime ReceivedDate { get; private set; }
    public string Status { get; private set; } = "Draft";
    public string? Notes { get; private set; }
    public List<GrnLine> Lines { get; private set; } = [];

    private GoodsReceiptNote() { }

    public static GoodsReceiptNote Create(Guid tenantId, string grnNumber, Guid purchaseOrderId, string poNumber,
        Guid supplierId, string supplierName, DateTime? receivedDate, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, GrnNumber = grnNumber,
            PurchaseOrderId = purchaseOrderId, PoNumber = poNumber,
            SupplierId = supplierId, SupplierName = supplierName,
            ReceivedDate = receivedDate ?? DateTime.UtcNow,
            Notes = notes?.Trim(),
        };

    public void AddLine(Guid tenantId, Guid poLineId, Guid productId, string productName, int receivedQty, decimal unitPrice)
        => Lines.Add(GrnLine.Create(tenantId, Id, poLineId, productId, productName, receivedQty, unitPrice));

    public void Confirm() { if (Status == "Draft") Status = "Confirmed"; }
}

public class GrnLine : Entity
{
    public Guid GrnId { get; private set; }
    public Guid PoLineId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public int ReceivedQty { get; private set; }
    public decimal UnitPrice { get; private set; }

    private GrnLine() { }

    public static GrnLine Create(Guid tenantId, Guid grnId, Guid poLineId, Guid productId, string productName, int receivedQty, decimal unitPrice)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, GrnId = grnId,
            PoLineId = poLineId, ProductId = productId,
            ProductName = productName, ReceivedQty = receivedQty, UnitPrice = unitPrice,
        };
}
