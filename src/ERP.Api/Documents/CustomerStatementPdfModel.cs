namespace ERP.Api.Documents;

public record CustomerStatementLineModel(
    string InvoiceNumber,
    DateTime InvoiceDate,
    DateTime? DueDate,
    decimal TotalAmount,
    decimal AmountPaid,
    decimal Balance,
    string Status);

public record CustomerStatementPdfModel(
    string OrganisationName,
    string CustomerName,
    DateTime GeneratedAt,
    decimal TotalInvoiced,
    decimal TotalPaid,
    decimal TotalOutstanding,
    IReadOnlyList<CustomerStatementLineModel> Lines);
