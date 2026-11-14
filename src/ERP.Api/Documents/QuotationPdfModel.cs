namespace ERP.Api.Documents;

public record QuotationPdfLineModel(string ProductName, int Qty, decimal UnitPrice, decimal TaxRatePercent, decimal LineTotal)
{
    public decimal TaxableAmount => LineTotal;
    public decimal TaxAmount     => Math.Round(TaxableAmount * TaxRatePercent / 100, 2);
    public decimal TotalWithTax  => TaxableAmount + TaxAmount;
}

public record QuotationPdfModel(
    string OrganisationName,
    byte[]? LogoBytes,
    string? OrgAddress,
    string? OrgPhone,
    string? OrgEmail,
    string? OrgPan,
    string QuoteNumber,
    DateTime QuoteDate,
    DateTime? ExpiryDate,
    string CustomerName,
    string? CustomerEmail,
    string? CustomerPhone,
    IReadOnlyList<QuotationPdfLineModel> Lines,
    decimal SubTotal,
    decimal TotalTax,
    decimal GrandTotal,
    string Status,
    string? Notes,
    string Currency = "INR");
