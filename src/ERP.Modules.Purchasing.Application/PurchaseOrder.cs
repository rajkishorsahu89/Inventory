using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Purchasing.Application;

public class PurchaseOrder : Entity
{
    public string PoNumber { get; private set; } = null!;
    public Guid SupplierId { get; private set; }
    public string SupplierName { get; private set; } = null!;
    public string Status { get; private set; } = "Draft";
    public DateTime OrderDate { get; private set; }
    public DateTime? ExpectedDate { get; private set; }
    public string? Notes { get; private set; }
    public DateTime? AcknowledgedAt { get; private set; }
    public string? AcknowledgementNote { get; private set; }
    // ISO 4217 code (e.g. "USD"). Amounts on lines are in this currency.
    public string Currency { get; private set; } = "INR";
    // Units of org base-currency per 1 unit of Currency. 1.0 when same currency.
    public decimal ExchangeRate { get; private set; } = 1m;
    public List<PurchaseOrderLine> Lines { get; private set; } = [];

    private PurchaseOrder() { }

    public static PurchaseOrder Create(Guid tenantId, string poNumber, Guid supplierId, string supplierName, DateTime? expectedDate, string? notes, string currency = "INR", decimal exchangeRate = 1m)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, PoNumber = poNumber,
            SupplierId = supplierId, SupplierName = supplierName,
            OrderDate = DateTime.UtcNow, ExpectedDate = expectedDate, Notes = notes?.Trim(),
            Currency = currency, ExchangeRate = exchangeRate,
        };

    public void AddLine(Guid productId, string productName, int orderedQty, decimal unitPrice, decimal taxRatePercent = 0m)
        => Lines.Add(PurchaseOrderLine.Create(TenantId, Id, productId, productName, orderedQty, unitPrice, taxRatePercent));

    public void Submit() { if (Status == "Draft") Status = "Submitted"; }
    public void Approve() { if (Status == "Submitted") Status = "Approved"; }
    public void PartiallyReceive() { if (Status == "Approved") Status = "PartiallyReceived"; }
    public void Receive() { if (Status is "Approved" or "PartiallyReceived") Status = "Received"; }
    public void Cancel() { if (Status is "Draft" or "Submitted") Status = "Cancelled"; }

    public void Acknowledge(string? note)
    {
        if (Status is "Submitted" or "Approved")
        {
            AcknowledgedAt = DateTime.UtcNow;
            AcknowledgementNote = note?.Trim();
        }
    }
}

public class PurchaseOrderLine : Entity
{
    public Guid PurchaseOrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public int OrderedQty { get; private set; }
    public int ReceivedQty { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal TaxRatePercent { get; private set; }

    private PurchaseOrderLine() { }

    public static PurchaseOrderLine Create(Guid tenantId, Guid orderId, Guid productId, string productName, int orderedQty, decimal unitPrice, decimal taxRatePercent = 0m)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, PurchaseOrderId = orderId,
            ProductId = productId, ProductName = productName, OrderedQty = orderedQty, UnitPrice = unitPrice,
            TaxRatePercent = taxRatePercent,
        };

    public void MarkReceived(int qty) => ReceivedQty = qty;
}
