using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Sales.Application;

public class SalesOrder : Entity
{
    public string SoNumber { get; private set; } = null!;
    public string CustomerName { get; private set; } = null!;
    public string? CustomerEmail { get; private set; }
    public string? CustomerPhone { get; private set; }
    public string Status { get; private set; } = "Draft";
    public DateTime OrderDate { get; private set; }
    public string? Notes { get; private set; }
    public List<SalesOrderLine> Lines { get; private set; } = [];

    private SalesOrder() { }

    public static SalesOrder Create(Guid tenantId, string soNumber, string customerName, string? customerEmail, string? customerPhone, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, SoNumber = soNumber,
            CustomerName = customerName.Trim(), CustomerEmail = customerEmail?.Trim(),
            CustomerPhone = customerPhone?.Trim(), Notes = notes?.Trim(), OrderDate = DateTime.UtcNow,
        };

    public void AddLine(Guid productId, string productName, int qty, decimal unitPrice)
        => Lines.Add(SalesOrderLine.Create(TenantId, Id, productId, productName, qty, unitPrice));

    public void Confirm() { if (Status == "Draft") Status = "Confirmed"; }
    public void Fulfill() { if (Status == "Confirmed") Status = "Fulfilled"; }
    public void Cancel() { if (Status is "Draft" or "Confirmed") Status = "Cancelled"; }
}

public class SalesOrderLine : Entity
{
    public Guid SalesOrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public int Qty { get; private set; }
    public decimal UnitPrice { get; private set; }

    private SalesOrderLine() { }

    public static SalesOrderLine Create(Guid tenantId, Guid orderId, Guid productId, string productName, int qty, decimal unitPrice)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, SalesOrderId = orderId,
            ProductId = productId, ProductName = productName, Qty = qty, UnitPrice = unitPrice,
        };
}
