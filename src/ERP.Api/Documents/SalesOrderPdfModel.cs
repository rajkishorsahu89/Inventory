namespace ERP.Api.Documents;

public record SalesOrderPdfLineModel(string ProductName, int Qty, decimal UnitPrice, decimal TaxRatePercent, decimal LineTotal)
{
    public decimal TaxableAmount => LineTotal;
    public decimal TaxAmount     => Math.Round(TaxableAmount * TaxRatePercent / 100, 2);
    public decimal TotalWithTax  => TaxableAmount + TaxAmount;
}

public record SalesOrderPdfModel(
    string OrganisationName,
    string? LogoUrl,
    byte[]? LogoBytes,
    string? OrgAddress,
    string? OrgPhone,
    string? OrgEmail,
    string? OrgPan,
    string SoNumber,
    DateTime OrderDate,
    string CustomerName,
    string? CustomerEmail,
    string? CustomerPhone,
    IReadOnlyList<SalesOrderPdfLineModel> Lines,
    decimal SubTotal,
    decimal TotalTax,
    decimal GrandTotal,
    string Status,
    string? Notes,
    string Currency = "INR",
    bool IsProforma = false);
