namespace ERP.Api.Documents;

public record SalesOrderPdfLineModel(string ProductName, int Qty, decimal UnitPrice, decimal LineTotal);

public record SalesOrderPdfModel(
    string OrganisationName,
    string SoNumber,
    DateTime OrderDate,
    string CustomerName,
    string? CustomerEmail,
    string? CustomerPhone,
    IReadOnlyList<SalesOrderPdfLineModel> Lines,
    decimal TotalAmount,
    string Status,
    string? Notes);
