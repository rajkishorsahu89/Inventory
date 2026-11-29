namespace ERP.Modules.Sales.Application;

public record SalesOrderLineDto(Guid Id, Guid ProductId, string ProductName, int Qty, decimal UnitPrice, decimal TaxRatePercent = 0m, int FulfilledQty = 0);
public record PartialFulfillLineRequest(Guid LineId, int FulfilledQty);
public record PartialFulfillOrderRequest(List<PartialFulfillLineRequest> Lines);

public record CustomerInvoiceDto(Guid Id, Guid SoId, string SoNumber, string CustomerName, string? CustomerEmail,
    string InvoiceNumber, DateTime InvoiceDate, DateTime? DueDate, decimal TotalAmount, decimal AmountPaid, string Status, string? Notes,
    decimal SubTotal = 0m, decimal TaxAmount = 0m, decimal CgstAmount = 0m, decimal SgstAmount = 0m, decimal IgstAmount = 0m);
public record CreateCustomerInvoiceRequest(Guid SoId, DateTime InvoiceDate, DateTime? DueDate, decimal TotalAmount, string? Notes);
public record RecordInvoicePaymentRequest(decimal Amount);
public record SalesOrderDto(Guid Id, string SoNumber, string CustomerName, string? CustomerEmail, string? CustomerPhone,
    string Status, DateTime OrderDate, string? Notes, IReadOnlyList<SalesOrderLineDto> Lines,
    string Currency = "INR", decimal ExchangeRate = 1m, string? RejectionReason = null, string? SalesPerson = null);
public record CreateSoLineRequest(Guid ProductId, string ProductName, int Qty, decimal UnitPrice, decimal TaxRatePercent = 0m);
public record CreateSalesOrderRequest(string CustomerName, string? CustomerEmail, string? CustomerPhone, string? Notes, List<CreateSoLineRequest> Lines, string Currency = "INR", decimal ExchangeRate = 1m, string? SalesPerson = null);
public record RejectSoRequest(string Reason);

// Customer master
public record CustomerDto(Guid Id, string Name, string? Email, string? Phone, string? ContactPerson, string? Address, bool IsActive, DateTime CreatedAt, decimal? CreditLimit = null);
public record CreateCustomerRequest(string Name, string? Email, string? Phone, string? ContactPerson, string? Address, decimal? CreditLimit = null);
public record UpdateCustomerRequest(string Name, string? Email, string? Phone, string? ContactPerson, string? Address, decimal? CreditLimit = null);

public record SalesQuotationLineDto(Guid Id, Guid ProductId, string ProductName, int Qty, decimal UnitPrice, decimal TaxRatePercent = 0m);
public record SalesQuotationDto(Guid Id, string QuoteNumber, string CustomerName, string? CustomerEmail, string? CustomerPhone, DateTime QuoteDate, DateTime? ExpiryDate, string Status, string? Notes, IReadOnlyList<SalesQuotationLineDto> Lines, string? SalesPerson = null);
public record CreateQuotationLineRequest(Guid ProductId, string ProductName, int Qty, decimal UnitPrice, decimal TaxRatePercent = 0m);
public record CreateQuotationRequest(string CustomerName, string? CustomerEmail, string? CustomerPhone, DateTime? ExpiryDate, string? Notes, List<CreateQuotationLineRequest> Lines, string? SalesPerson = null);
public record ConvertQuotationToOrderRequest(string? Notes);

public interface ISalesService
{
    Task<IReadOnlyList<SalesOrderDto>> GetOrders(CancellationToken ct);
    Task<SalesOrderDto?> GetOrder(Guid id, CancellationToken ct);
    Task<Guid> CreateOrder(Guid tenantId, CreateSalesOrderRequest request, CancellationToken ct);
    Task SubmitOrder(Guid id, bool overrideCreditLimit, CancellationToken ct);
    Task ConfirmOrder(Guid id, CancellationToken ct);
    Task RejectOrder(Guid id, string reason, CancellationToken ct);
    Task FulfillOrder(Guid id, CancellationToken ct);
    Task PartialFulfillOrder(Guid id, PartialFulfillOrderRequest request, CancellationToken ct);
    Task CancelOrder(Guid id, CancellationToken ct);

    // Customer master
    Task<IReadOnlyList<CustomerDto>> GetCustomers(CancellationToken ct);
    Task<Guid> CreateCustomer(Guid tenantId, CreateCustomerRequest request, CancellationToken ct);
    Task UpdateCustomer(Guid id, UpdateCustomerRequest request, CancellationToken ct);
    Task DeleteCustomer(Guid id, CancellationToken ct);

    // Quotations
    Task<IReadOnlyList<SalesQuotationDto>> GetQuotations(CancellationToken ct);
    Task<IReadOnlyList<SalesQuotationDto>> GetQuotationsByCustomerEmail(Guid tenantId, string email, CancellationToken ct);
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
    Task EscalateTicket(Guid id, CancellationToken ct);

    // Sales Returns
    Task<IReadOnlyList<SalesReturnDto>> GetReturns(CancellationToken ct);
    Task<Guid> CreateReturn(Guid tenantId, CreateSalesReturnRequest request, CancellationToken ct);
    Task ApproveReturn(Guid id, CancellationToken ct);
    Task ReceiveReturn(Guid id, CancellationToken ct);
    Task CancelReturn(Guid id, CancellationToken ct);

    // Dunning
    Task<IReadOnlyList<OverdueInvoiceDto>> GetOverdueInvoices(CancellationToken ct);
    Task<IReadOnlyList<DunningNoticeDto>> GetDunningNotices(CancellationToken ct);
    Task<Guid> CreateDunningNotice(Guid tenantId, Guid invoiceId, CancellationToken ct);

    // AR Aging
    Task<ArAgingDto> GetArAging(DateTime? asOf, DateTime? fromDate, CancellationToken ct);

    // GST Summary
    Task<GstSummaryDto> GetGstSummary(int year, int month, CancellationToken ct);

    // Price Lists
    Task<IReadOnlyList<PriceListDto>> GetPriceLists(CancellationToken ct);
    Task<PriceListDto?> GetPriceList(Guid id, CancellationToken ct);
    Task<Guid> CreatePriceList(Guid tenantId, CreatePriceListRequest request, CancellationToken ct);
    Task UpdatePriceList(Guid id, UpdatePriceListRequest request, CancellationToken ct);
    Task DeletePriceList(Guid id, CancellationToken ct);
    Task UpsertPriceListLine(Guid priceListId, Guid tenantId, UpsertPriceListLineRequest request, CancellationToken ct);
    Task RemovePriceListLine(Guid priceListId, Guid productId, CancellationToken ct);
    Task<decimal?> GetProductPrice(Guid priceListId, Guid productId, CancellationToken ct);
}

// Credit Notes
public record CreditNoteDto(Guid Id, string CreditNoteNumber, Guid InvoiceId, string InvoiceNumber,
    string CustomerName, DateTime CreditNoteDate, decimal Amount, string Reason, string Status, DateTime CreatedAt);
public record CreateCreditNoteRequest(Guid InvoiceId, DateTime CreditNoteDate, decimal Amount, string Reason);

// Support Tickets
public record SupportTicketDto(Guid Id, string TicketNumber, string CustomerName, string Subject,
    string Status, string Priority, string? AssignedTo, DateTime CreatedAt, DateTime? ResolvedAt,
    DateTime? SlaResponseDue = null, DateTime? SlaResolutionDue = null, bool SlaBreached = false, int EscalationLevel = 0);
public record TicketCommentDto(Guid Id, string Author, string Content, DateTime CreatedAt);
public record SupportTicketDetailDto(Guid Id, string TicketNumber, string CustomerName, string Subject,
    string Description, string Status, string Priority, string? AssignedTo, DateTime CreatedAt,
    DateTime? ResolvedAt, IReadOnlyList<TicketCommentDto> Comments,
    DateTime? SlaResponseDue = null, DateTime? SlaResolutionDue = null, bool SlaBreached = false, int EscalationLevel = 0);
public record CreateTicketRequest(string CustomerName, string Subject, string Description, string Priority);
public record AddCommentRequest(string Author, string Content);
public record AssignTicketRequest(string AssignedTo);

// Sales Returns
public record SalesReturnLineDto(Guid Id, Guid ProductId, string ProductName, int Qty, decimal UnitPrice);
public record SalesReturnDto(Guid Id, string ReturnNumber, Guid? SalesOrderId, string? SoNumber,
    string CustomerName, DateTime ReturnDate, string Reason, string Status, string? Notes,
    IReadOnlyList<SalesReturnLineDto> Lines);
public record CreateReturnLineRequest(Guid ProductId, string ProductName, int Qty, decimal UnitPrice);
public record CreateSalesReturnRequest(Guid? SalesOrderId, string CustomerName, string Reason, string? Notes, List<CreateReturnLineRequest> Lines);

// Dunning
public record DunningNoticeDto(Guid Id, string NoticeNumber, Guid InvoiceId, string InvoiceNumber,
    string CustomerName, decimal OutstandingAmount, DateTime DueDate, int DaysOverdue, int Level,
    DateTime SentDate, string Status, string? Notes);
public record OverdueInvoiceDto(Guid Id, string InvoiceNumber, string CustomerName, decimal Outstanding,
    DateTime DueDate, int DaysOverdue, int CurrentDunningLevel);

// GST
public record GstMonthLineDto(string Month, decimal TaxableValue, decimal IgstAmount, decimal CgstAmount, decimal SgstAmount);
public record GstSummaryDto(int Year, int Month, decimal TotalSales, decimal TotalPurchases,
    decimal OutputTax, decimal InputTax, decimal NetTaxPayable,
    IReadOnlyList<GstMonthLineDto> OutputLines, IReadOnlyList<GstMonthLineDto> InputLines);

// AR Aging
public record ArAgingLineDto(string CustomerName, decimal Current, decimal Days30, decimal Days60, decimal Days90, decimal Over90, decimal Total);
public record ArAgingDto(decimal TotalCurrent, decimal TotalDays30, decimal TotalDays60, decimal TotalDays90, decimal TotalOver90, decimal GrandTotal, IReadOnlyList<ArAgingLineDto> Lines);

// Customer statement
public record CustomerStatementLineDto(string InvoiceNumber, DateTime InvoiceDate, DateTime? DueDate,
    decimal TotalAmount, decimal AmountPaid, decimal Balance, string Status);
public record CustomerStatementDto(Guid CustomerId, string CustomerName, decimal TotalInvoiced,
    decimal TotalPaid, decimal TotalOutstanding, IReadOnlyList<CustomerStatementLineDto> Lines);

// Price Lists
public record PriceListLineDto(Guid Id, Guid ProductId, string ProductName, decimal UnitPrice);
public record PriceListDto(Guid Id, string Name, string? Description, bool IsActive, DateTime CreatedAt, IReadOnlyList<PriceListLineDto> Lines);
public record CreatePriceListRequest(string Name, string? Description);
public record UpdatePriceListRequest(string Name, string? Description, bool IsActive);
public record UpsertPriceListLineRequest(Guid ProductId, string ProductName, decimal UnitPrice);

// Delivery
public record DeliveryLineDto(Guid Id, Guid SoLineId, Guid ProductId, string ProductName, int OrderedQty, int DeliveredQty);
public record DeliveryDto(Guid Id, string DeliveryNumber, Guid SoId, string SoNumber, string CustomerName,
    string? DeliveryAddress, DateTime ScheduledDate, DateTime? ActualDate, string Status,
    string? TrackingNumber, string? Notes, DateTime CreatedAt, IReadOnlyList<DeliveryLineDto>? Lines = null);
public record CreateDeliveryLineRequest(Guid SoLineId, Guid ProductId, string ProductName, int OrderedQty, int DeliveredQty);
public record CreateDeliveryRequest(Guid SoId, DateTime ScheduledDate, string? DeliveryAddress, string? TrackingNumber, string? Notes, List<CreateDeliveryLineRequest>? Lines = null);
public record DispatchRequest(string? TrackingNumber);

// Commissions
public record SalesCommissionDto(Guid Id, string SalesPerson, DateTime PeriodFrom, DateTime PeriodTo,
    decimal TotalSales, decimal CommissionRate, decimal CommissionAmount, string Status, string? Notes, DateTime CreatedAt);
public record CreateSalesCommissionRequest(string SalesPerson, DateTime PeriodFrom, DateTime PeriodTo,
    decimal TotalSales, decimal CommissionRate, string? Notes);
