namespace ERP.Api.Documents;

public record InvoicePdfLineModel(string ProductName, int Qty, decimal UnitPrice, decimal TaxRatePercent, decimal LineTotal)
{
    public decimal TaxableAmount => LineTotal;
    public decimal TaxAmount     => Math.Round(TaxableAmount * TaxRatePercent / 100, 2);
    public decimal TotalWithTax  => TaxableAmount + TaxAmount;
}

public record InvoicePdfModel(
    string OrganisationName,
    byte[]? LogoBytes,
    string? OrgAddress,
    string? OrgPhone,
    string? OrgEmail,
    string? OrgPan,
    string InvoiceNumber,
    DateTime InvoiceDate,
    DateTime? DueDate,
    string CustomerName,
    string? CustomerEmail,
    string? CustomerPhone,
    string SoNumber,
    IReadOnlyList<InvoicePdfLineModel> Lines,
    decimal SubTotal,
    decimal TotalTax,
    decimal GrandTotal,
    decimal AmountPaid,
    string Status,
    string Currency = "INR");
