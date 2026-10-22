namespace ERP.Modules.Pos.Application;

public class PosSale
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string ReceiptNumber { get; private set; } = string.Empty;
    public DateTime SaleDate { get; private set; }
    public string? CustomerName { get; private set; }
    public string? CustomerPhone { get; private set; }
    public string? CustomerAddress { get; private set; }
    public decimal SubTotal { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string PaymentMethod { get; private set; } = string.Empty;
    public string Status { get; private set; } = string.Empty;
    public string? Notes { get; private set; }
    public int PointsUsed { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public List<PosSaleLine> Lines { get; private set; } = new();

    private PosSale() { }

    public static PosSale Create(Guid tenantId, string receiptNumber, DateTime saleDate,
        string? customerName, string? customerPhone, string? customerAddress,
        decimal subTotal, decimal discountAmount, decimal taxAmount,
        string paymentMethod, string? notes, int pointsUsed = 0)
    {
        var total = subTotal - discountAmount + taxAmount;
        return new PosSale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ReceiptNumber = receiptNumber,
            SaleDate = saleDate,
            CustomerName = customerName,
            CustomerPhone = customerPhone,
            CustomerAddress = customerAddress,
            SubTotal = subTotal,
            DiscountAmount = discountAmount,
            TaxAmount = taxAmount,
            TotalAmount = total,
            PaymentMethod = paymentMethod,
            Status = "Completed",
            Notes = notes,
            PointsUsed = pointsUsed,
            CreatedAt = DateTime.UtcNow,
        };
    }

    public void AddLine(Guid tenantId, string productCode, string productName, int quantity, decimal unitPrice, decimal discountPct)
    {
        var lineTotal = quantity * unitPrice * (1 - discountPct / 100m);
        Lines.Add(PosSaleLine.Create(tenantId, Id, productCode, productName, quantity, unitPrice, discountPct, lineTotal));
    }

    public void Void() => Status = "Voided";
    public void MarkAsReturn() => Status = "Return";
}

public class PosSaleLine
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid SaleId { get; private set; }
    public string ProductCode { get; private set; } = string.Empty;
    public string ProductName { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal DiscountPct { get; private set; }
    public decimal LineTotal { get; private set; }

    private PosSaleLine() { }

    public static PosSaleLine Create(Guid tenantId, Guid saleId, string productCode, string productName,
        int quantity, decimal unitPrice, decimal discountPct, decimal lineTotal)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = saleId,
            ProductCode = productCode,
            ProductName = productName,
            Quantity = quantity,
            UnitPrice = unitPrice,
            DiscountPct = discountPct,
            LineTotal = lineTotal,
        };
}
