namespace ERP.Modules.Pos.Application;

public class PosSalePayment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid SaleId { get; set; }
    public string Method { get; set; } = null!;
    public decimal Amount { get; set; }
}

public class PosDiscountRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public string Category { get; set; } = null!;
    public decimal DiscountPct { get; set; }
    public decimal? MinCartValue { get; set; }
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

public class PosHardwareSettings
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public string? CashDrawerWebhookUrl { get; set; }
    public string? ReceiptPrinterWebhookUrl { get; set; }
    public bool PrintReceiptOnSale { get; set; }
}

public class ShiftCloseRecord
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public DateTime ShiftDate { get; private set; }
    public decimal CountedCash { get; private set; }
    public decimal RecordedCash { get; private set; }
    public decimal Variance { get; private set; }
    public string? Notes { get; private set; }
    public string ClosedBy { get; private set; } = string.Empty;
    public DateTime ClosedAt { get; private set; }
    public List<ShiftCloseDenomination> Denominations { get; private set; } = new();

    private ShiftCloseRecord() { }

    public static ShiftCloseRecord Create(Guid tenantId, DateTime shiftDate, decimal countedCash,
        decimal recordedCash, string? notes, string closedBy,
        List<SaveShiftCloseDenomination> denominations)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ShiftDate = shiftDate.Date,
            CountedCash = countedCash,
            RecordedCash = recordedCash,
            Variance = countedCash - recordedCash,
            Notes = notes,
            ClosedBy = closedBy,
            ClosedAt = DateTime.UtcNow,
            Denominations = denominations
                .Select(d => new ShiftCloseDenomination { Value = d.Value, Count = d.Count })
                .ToList(),
        };
}

public class ShiftCloseDenomination
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ShiftCloseRecordId { get; set; }
    public int Value { get; set; }
    public int Count { get; set; }
}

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
