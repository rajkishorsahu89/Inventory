using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Sales.Application;

public class SalesOrder : Entity
{
    public string SoNumber { get; private set; } = null!;
    public string CustomerName { get; private set; } = null!;
    public string? CustomerEmail { get; private set; }
    public string? CustomerPhone { get; private set; }
    public string Status { get; private set; } = "Draft";
    public string? RejectionReason { get; private set; }
    public DateTime OrderDate { get; private set; }
    public string? Notes { get; private set; }
    public string? SalesPerson { get; private set; }
    // ISO 4217 code (e.g. "USD"). Amounts on lines are in this currency.
    public string Currency { get; private set; } = "INR";
    // Units of org base-currency per 1 unit of Currency. 1.0 when same currency.
    public decimal ExchangeRate { get; private set; } = 1m;
    public List<SalesOrderLine> Lines { get; private set; } = [];

    private SalesOrder() { }

    public static SalesOrder Create(Guid tenantId, string soNumber, string customerName, string? customerEmail, string? customerPhone, string? notes, string currency = "INR", decimal exchangeRate = 1m, string? salesPerson = null)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, SoNumber = soNumber,
            CustomerName = customerName.Trim(), CustomerEmail = customerEmail?.Trim(),
            CustomerPhone = customerPhone?.Trim(), Notes = notes?.Trim(), OrderDate = DateTime.UtcNow,
            Currency = currency, ExchangeRate = exchangeRate, SalesPerson = salesPerson?.Trim(),
        };

    public void AddLine(Guid productId, string productName, int qty, decimal unitPrice, decimal taxRatePercent = 0m)
        => Lines.Add(SalesOrderLine.Create(TenantId, Id, productId, productName, qty, unitPrice, taxRatePercent));

    public void Submit() { if (Status == "Draft") Status = "PendingApproval"; }
    public void Confirm() { if (Status is "Draft" or "PendingApproval") Status = "Confirmed"; }
    public void Reject(string reason) { if (Status == "PendingApproval") { Status = "Draft"; RejectionReason = reason; } }
    public void Fulfill() { if (Status == "Confirmed") Status = "Fulfilled"; }
    public void PartialFulfill() { if (Status == "Confirmed") Status = "PartiallyFulfilled"; }
    public void Cancel() { if (Status is "Draft" or "PendingApproval" or "Confirmed" or "PartiallyFulfilled") Status = "Cancelled"; }
}

public class SalesOrderLine : Entity
{
    public Guid SalesOrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public int Qty { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal TaxRatePercent { get; private set; }
    public int FulfilledQty { get; private set; }

    private SalesOrderLine() { }

    public static SalesOrderLine Create(Guid tenantId, Guid orderId, Guid productId, string productName, int qty, decimal unitPrice, decimal taxRatePercent = 0m)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, SalesOrderId = orderId,
            ProductId = productId, ProductName = productName, Qty = qty, UnitPrice = unitPrice,
            TaxRatePercent = taxRatePercent,
        };

    public void SetFulfilledQty(int qty) => FulfilledQty = qty;
}
