namespace ERP.Api.Documents;

public record InvoicePdfLineModel(string ProductName, int Qty, decimal UnitPrice, decimal LineTotal);

public record InvoicePdfModel(
    string OrganisationName,
    string InvoiceNumber,
    DateTime InvoiceDate,
    DateTime? DueDate,
    string CustomerName,
    string? CustomerEmail,
    string SoNumber,
    IReadOnlyList<InvoicePdfLineModel> Lines,
    decimal TotalAmount,
    decimal AmountPaid,
    string Status);
