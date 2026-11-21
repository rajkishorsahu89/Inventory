using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Sales.Application;

public class SalesQuotation : Entity
{
    public string QuoteNumber { get; private set; } = null!;
    public string CustomerName { get; private set; } = null!;
    public string? CustomerEmail { get; private set; }
    public string? CustomerPhone { get; private set; }
    public DateTime QuoteDate { get; private set; }
    public DateTime? ExpiryDate { get; private set; }
    public string Status { get; private set; } = "Draft"; // Draft / Sent / Accepted / Rejected / Converted
    public string? Notes { get; private set; }
    public string? SalesPerson { get; private set; }
    public List<SalesQuotationLine> Lines { get; private set; } = [];

    private SalesQuotation() { }

    public static SalesQuotation Create(Guid tenantId, string quoteNumber, string customerName,
        string? customerEmail, string? customerPhone, DateTime? expiryDate, string? notes, string? salesPerson = null)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, QuoteNumber = quoteNumber,
            CustomerName = customerName.Trim(), CustomerEmail = customerEmail?.Trim(),
            CustomerPhone = customerPhone?.Trim(), QuoteDate = DateTime.UtcNow,
            ExpiryDate = expiryDate, Notes = notes?.Trim(), SalesPerson = salesPerson?.Trim(),
        };

    public void AddLine(Guid productId, string productName, int qty, decimal unitPrice, decimal taxRatePercent = 0m)
        => Lines.Add(SalesQuotationLine.Create(TenantId, Id, productId, productName, qty, unitPrice, taxRatePercent));

    public void Send() => Status = "Sent";
    public void Accept() => Status = "Accepted";
    public void Reject() => Status = "Rejected";
    public void MarkConverted() => Status = "Converted";
}

public class SalesQuotationLine : Entity
{
    public Guid QuotationId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public int Qty { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal TaxRatePercent { get; private set; }

    private SalesQuotationLine() { }

    public static SalesQuotationLine Create(Guid tenantId, Guid quotationId, Guid productId, string productName, int qty, decimal unitPrice, decimal taxRatePercent = 0m)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, QuotationId = quotationId, ProductId = productId, ProductName = productName, Qty = qty, UnitPrice = unitPrice, TaxRatePercent = taxRatePercent };
}
