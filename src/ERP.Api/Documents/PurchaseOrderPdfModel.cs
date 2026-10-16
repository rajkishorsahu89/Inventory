namespace ERP.Api.Documents;

public record PurchaseOrderPdfLineModel(string ProductName, int OrderedQty, decimal UnitPrice, decimal LineTotal);

public record PurchaseOrderPdfModel(
    string OrganisationName,
    string PoNumber,
    DateTime OrderDate,
    DateTime? ExpectedDate,
    string SupplierName,
    IReadOnlyList<PurchaseOrderPdfLineModel> Lines,
    decimal TotalAmount,
    string Status,
    string? Notes);
