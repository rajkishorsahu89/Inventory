using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Purchasing.Application;

public class PurchaseRfq : Entity
{
    public string RfqNumber { get; private set; } = null!;
    public Guid SupplierId { get; private set; }
    public string SupplierName { get; private set; } = null!;
    public DateTime RfqDate { get; private set; }
    public DateTime? ExpiryDate { get; private set; }
    public string Status { get; private set; } = "Draft"; // Draft / Sent / Received / Converted / Cancelled
    public string? Notes { get; private set; }
    public string? ResponseNotes { get; private set; }
    public List<PurchaseRfqLine> Lines { get; private set; } = [];

    private PurchaseRfq() { }

    public static PurchaseRfq Create(Guid tenantId, string rfqNumber, Guid supplierId, string supplierName,
        DateTime? expiryDate, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, RfqNumber = rfqNumber,
            SupplierId = supplierId, SupplierName = supplierName.Trim(),
            RfqDate = DateTime.UtcNow, ExpiryDate = expiryDate, Notes = notes?.Trim(),
        };

    public void AddLine(Guid productId, string productName, int qty, decimal? unitPrice)
        => Lines.Add(PurchaseRfqLine.Create(TenantId, Id, productId, productName, qty, unitPrice));

    public void Send() => Status = "Sent";
    public void MarkReceived() => Status = "Received";
    public void MarkConverted() => Status = "Converted";
    public void Cancel() => Status = "Cancelled";

    public void SubmitResponse(string? notes)
    {
        ResponseNotes = notes?.Trim();
        Status = "Received";
    }

    public void RespondToLine(Guid lineId, decimal quotedPrice)
        => Lines.FirstOrDefault(l => l.Id == lineId)?.SetQuote(quotedPrice);
}

public class PurchaseRfqLine : Entity
{
    public Guid RfqId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public int Qty { get; private set; }
    public decimal? UnitPrice { get; private set; }

    private PurchaseRfqLine() { }

    public static PurchaseRfqLine Create(Guid tenantId, Guid rfqId, Guid productId, string productName, int qty, decimal? unitPrice)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, RfqId = rfqId, ProductId = productId, ProductName = productName, Qty = qty, UnitPrice = unitPrice };

    public void SetQuote(decimal price) => UnitPrice = price;
}
