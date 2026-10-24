namespace ERP.Modules.Sales.Application;

public record SalesOrderLineDto(Guid Id, Guid ProductId, string ProductName, int Qty, decimal UnitPrice, decimal TaxRatePercent = 0m);

public record CustomerInvoiceDto(Guid Id, Guid SoId, string SoNumber, string CustomerName, string? CustomerEmail,
    string InvoiceNumber, DateTime InvoiceDate, DateTime? DueDate, decimal TotalAmount, decimal AmountPaid, string Status, string? Notes);
public record CreateCustomerInvoiceRequest(Guid SoId, DateTime InvoiceDate, DateTime? DueDate, decimal TotalAmount, string? Notes);
public record RecordInvoicePaymentRequest(decimal Amount);
public record SalesOrderDto(Guid Id, string SoNumber, string CustomerName, string? CustomerEmail, string? CustomerPhone,
    string Status, DateTime OrderDate, string? Notes, IReadOnlyList<SalesOrderLineDto> Lines,
    string Currency = "INR", decimal ExchangeRate = 1m);
public record CreateSoLineRequest(Guid ProductId, string ProductName, int Qty, decimal UnitPrice, decimal TaxRatePercent = 0m);
public record CreateSalesOrderRequest(string CustomerName, string? CustomerEmail, string? CustomerPhone, string? Notes, List<CreateSoLineRequest> Lines, string Currency = "INR", decimal ExchangeRate = 1m);

// Customer master
public record CustomerDto(Guid Id, string Name, string? Email, string? Phone, string? ContactPerson, string? Address, bool IsActive, DateTime CreatedAt);
public record CreateCustomerRequest(string Name, string? Email, string? Phone, string? ContactPerson, string? Address);
public record UpdateCustomerRequest(string Name, string? Email, string? Phone, string? ContactPerson, string? Address);

public record SalesQuotationLineDto(Guid Id, Guid ProductId, string ProductName, int Qty, decimal UnitPrice, decimal TaxRatePercent = 0m);
public record SalesQuotationDto(Guid Id, string QuoteNumber, string CustomerName, string? CustomerEmail, string? CustomerPhone, DateTime QuoteDate, DateTime? ExpiryDate, string Status, string? Notes, IReadOnlyList<SalesQuotationLineDto> Lines);
public record CreateQuotationLineRequest(Guid ProductId, string ProductName, int Qty, decimal UnitPrice, decimal TaxRatePercent = 0m);
public record CreateQuotationRequest(string CustomerName, string? CustomerEmail, string? CustomerPhone, DateTime? ExpiryDate, string? Notes, List<CreateQuotationLineRequest> Lines);
public record ConvertQuotationToOrderRequest(string? Notes);

public interface ISalesService
{
    Task<IReadOnlyList<SalesOrderDto>> GetOrders(CancellationToken ct);
    Task<SalesOrderDto?> GetOrder(Guid id, CancellationToken ct);
    Task<Guid> CreateOrder(Guid tenantId, CreateSalesOrderRequest request, CancellationToken ct);
    Task ConfirmOrder(Guid id, CancellationToken ct);
    Task FulfillOrder(Guid id, CancellationToken ct);
    Task CancelOrder(Guid id, CancellationToken ct);

    // Customer master
    Task<IReadOnlyList<CustomerDto>> GetCustomers(CancellationToken ct);
    Task<Guid> CreateCustomer(Guid tenantId, CreateCustomerRequest request, CancellationToken ct);
    Task UpdateCustomer(Guid id, UpdateCustomerRequest request, CancellationToken ct);
    Task DeleteCustomer(Guid id, CancellationToken ct);

    // Quotations
    Task<IReadOnlyList<SalesQuotationDto>> GetQuotations(CancellationToken ct);
    Task<SalesQuotationDto?> GetQuotation(Guid id, CancellationToken ct);
    Task<Guid> CreateQuotation(Guid tenantId, CreateQuotationRequest request, CancellationToken ct);
    Task SendQuotation(Guid id, CancellationToken ct);
    Task AcceptQuotation(Guid id, CancellationToken ct);
    Task RejectQuotation(Guid id, CancellationToken ct);
    Task<Guid> ConvertQuotationToOrder(Guid id, CancellationToken ct);

    // Customer invoices (AR)
    Task<IReadOnlyList<CustomerInvoiceDto>> GetInvoices(CancellationToken ct);
    Task<CustomerInvoiceDto?> GetInvoice(Guid id, CancellationToken ct);
    Task<Guid> CreateInvoice(Guid tenantId, CreateCustomerInvoiceRequest request, CancellationToken ct);
    Task RecordInvoicePayment(Guid id, RecordInvoicePaymentRequest request, CancellationToken ct);
    Task<CustomerStatementDto?> GetCustomerStatement(Guid customerId, CancellationToken ct);

    // Delivery
    Task<IReadOnlyList<DeliveryDto>> GetDeliveries(CancellationToken ct);
    Task<DeliveryDto?> GetDelivery(Guid id, CancellationToken ct);
    Task<Guid> CreateDelivery(Guid tenantId, CreateDeliveryRequest request, CancellationToken ct);
    Task DispatchDelivery(Guid id, string? trackingNumber, CancellationToken ct);
    Task DeliverDelivery(Guid id, CancellationToken ct);
    Task CancelDelivery(Guid id, CancellationToken ct);

    // Commissions
    Task<IReadOnlyList<SalesCommissionDto>> GetCommissions(CancellationToken ct);
    Task<Guid> CreateCommission(Guid tenantId, CreateSalesCommissionRequest request, CancellationToken ct);
    Task ApproveCommission(Guid id, CancellationToken ct);
    Task PayCommission(Guid id, CancellationToken ct);

    // Credit Notes
    Task<IReadOnlyList<CreditNoteDto>> GetCreditNotes(CancellationToken ct);
    Task<Guid> CreateCreditNote(Guid tenantId, CreateCreditNoteRequest request, CancellationToken ct);
    Task ApproveCreditNote(Guid id, CancellationToken ct);

    // Support Tickets
    Task<IReadOnlyList<SupportTicketDto>> GetTickets(CancellationToken ct);
    Task<SupportTicketDetailDto?> GetTicket(Guid id, CancellationToken ct);
    Task<Guid> CreateTicket(Guid tenantId, CreateTicketRequest request, CancellationToken ct);
    Task AssignTicket(Guid id, string assignedTo, CancellationToken ct);
    Task ResolveTicket(Guid id, CancellationToken ct);
    Task CloseTicket(Guid id, CancellationToken ct);
    Task ReopenTicket(Guid id, CancellationToken ct);
    Task AddComment(Guid tenantId, Guid ticketId, string author, string content, CancellationToken ct);

    // GST Summary
    Task<GstSummaryDto> GetGstSummary(int year, int month, CancellationToken ct);
}

// Credit Notes
public record CreditNoteDto(Guid Id, string CreditNoteNumber, Guid InvoiceId, string InvoiceNumber,
    string CustomerName, DateTime CreditNoteDate, decimal Amount, string Reason, string Status, DateTime CreatedAt);
public record CreateCreditNoteRequest(Guid InvoiceId, DateTime CreditNoteDate, decimal Amount, string Reason);

// Support Tickets
public record SupportTicketDto(Guid Id, string TicketNumber, string CustomerName, string Subject,
    string Status, string Priority, string? AssignedTo, DateTime CreatedAt, DateTime? ResolvedAt);
public record TicketCommentDto(Guid Id, string Author, string Content, DateTime CreatedAt);
public record SupportTicketDetailDto(Guid Id, string TicketNumber, string CustomerName, string Subject,
    string Description, string Status, string Priority, string? AssignedTo, DateTime CreatedAt,
    DateTime? ResolvedAt, IReadOnlyList<TicketCommentDto> Comments);
public record CreateTicketRequest(string CustomerName, string Subject, string Description, string Priority);
public record AddCommentRequest(string Author, string Content);
public record AssignTicketRequest(string AssignedTo);

// GST
public record GstMonthLineDto(string Month, decimal TaxableValue, decimal IgstAmount, decimal CgstAmount, decimal SgstAmount);
public record GstSummaryDto(int Year, int Month, decimal TotalSales, decimal TotalPurchases,
    decimal OutputTax, decimal InputTax, decimal NetTaxPayable,
    IReadOnlyList<GstMonthLineDto> OutputLines, IReadOnlyList<GstMonthLineDto> InputLines);

// Customer statement
public record CustomerStatementLineDto(string InvoiceNumber, DateTime InvoiceDate, DateTime? DueDate,
    decimal TotalAmount, decimal AmountPaid, decimal Balance, string Status);
public record CustomerStatementDto(Guid CustomerId, string CustomerName, decimal TotalInvoiced,
    decimal TotalPaid, decimal TotalOutstanding, IReadOnlyList<CustomerStatementLineDto> Lines);

// Delivery
public record DeliveryDto(Guid Id, string DeliveryNumber, Guid SoId, string SoNumber, string CustomerName,
    string? DeliveryAddress, DateTime ScheduledDate, DateTime? ActualDate, string Status,
    string? TrackingNumber, string? Notes, DateTime CreatedAt);
public record CreateDeliveryRequest(Guid SoId, DateTime ScheduledDate, string? DeliveryAddress, string? TrackingNumber, string? Notes);
public record DispatchRequest(string? TrackingNumber);

// Commissions
public record SalesCommissionDto(Guid Id, string SalesPerson, DateTime PeriodFrom, DateTime PeriodTo,
    decimal TotalSales, decimal CommissionRate, decimal CommissionAmount, string Status, string? Notes, DateTime CreatedAt);
public record CreateSalesCommissionRequest(string SalesPerson, DateTime PeriodFrom, DateTime PeriodTo,
    decimal TotalSales, decimal CommissionRate, string? Notes);
