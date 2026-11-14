namespace ERP.Api.Documents;

public record PurchaseOrderPdfLineModel(string ProductName, int OrderedQty, decimal UnitPrice, decimal TaxRatePercent, decimal LineTotal)
{
    public decimal TaxableAmount => LineTotal;
    public decimal TaxAmount     => Math.Round(TaxableAmount * TaxRatePercent / 100, 2);
    public decimal TotalWithTax  => TaxableAmount + TaxAmount;
}

public record PurchaseOrderPdfModel(
    string OrganisationName,
    byte[]? LogoBytes,
    string? OrgAddress,
    string? OrgPhone,
    string? OrgEmail,
    string? OrgPan,
    string PoNumber,
    DateTime OrderDate,
    DateTime? ExpectedDate,
    string SupplierName,
    string? SupplierEmail,
    IReadOnlyList<PurchaseOrderPdfLineModel> Lines,
    decimal SubTotal,
    decimal TotalTax,
    decimal GrandTotal,
    string Status,
    string? Notes,
    string Currency = "INR");
