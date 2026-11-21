using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Sales.Application;

public class SalesReturn : Entity
{
    public string ReturnNumber { get; private set; } = null!;
    public Guid? SalesOrderId { get; private set; }
    public string? SoNumber { get; private set; }
    public string CustomerName { get; private set; } = null!;
    public DateTime ReturnDate { get; private set; }
    public string Reason { get; private set; } = null!;
    public string Status { get; private set; } = "Pending"; // Pending | Approved | Received | Cancelled
    public string? Notes { get; private set; }
    public List<SalesReturnLine> Lines { get; private set; } = [];

    private SalesReturn() { }

    public static SalesReturn Create(Guid tenantId, string returnNumber, Guid? soId, string? soNumber,
        string customerName, string reason, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, ReturnNumber = returnNumber,
            SalesOrderId = soId, SoNumber = soNumber, CustomerName = customerName,
            Reason = reason, Notes = notes, ReturnDate = DateTime.UtcNow,
        };

    public void AddLine(Guid productId, string productName, int qty, decimal unitPrice)
        => Lines.Add(SalesReturnLine.Create(TenantId, Id, productId, productName, qty, unitPrice));

    public void Approve() { if (Status == "Pending") Status = "Approved"; }
    public void Receive() { if (Status == "Approved") Status = "Received"; }
    public void Cancel() { if (Status is "Pending" or "Approved") Status = "Cancelled"; }
}

public class SalesReturnLine : Entity
{
    public Guid SalesReturnId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public int Qty { get; private set; }
    public decimal UnitPrice { get; private set; }

    private SalesReturnLine() { }

    public static SalesReturnLine Create(Guid tenantId, Guid returnId, Guid productId, string productName, int qty, decimal unitPrice)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, SalesReturnId = returnId,
            ProductId = productId, ProductName = productName, Qty = qty, UnitPrice = unitPrice,
        };
}
