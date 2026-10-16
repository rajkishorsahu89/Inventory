namespace ERP.Api.Documents;

public record QuotationPdfLineModel(string ProductName, int Qty, decimal UnitPrice, decimal LineTotal);

public record QuotationPdfModel(
    string OrganisationName,
    string QuoteNumber,
    DateTime QuoteDate,
    DateTime? ExpiryDate,
    string CustomerName,
    string? CustomerEmail,
    string? CustomerPhone,
    IReadOnlyList<QuotationPdfLineModel> Lines,
    decimal TotalAmount,
    string Status,
    string? Notes);
