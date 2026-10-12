namespace ERP.Modules.Sales.Application;

public record SalesOrderLineDto(Guid Id, Guid ProductId, string ProductName, int Qty, decimal UnitPrice);

public record CustomerInvoiceDto(Guid Id, Guid SoId, string SoNumber, string CustomerName, string? CustomerEmail,
    string InvoiceNumber, DateTime InvoiceDate, DateTime? DueDate, decimal TotalAmount, decimal AmountPaid, string Status, string? Notes);
public record CreateCustomerInvoiceRequest(Guid SoId, string InvoiceNumber, DateTime InvoiceDate, DateTime? DueDate, decimal TotalAmount, string? Notes);
public record RecordInvoicePaymentRequest(decimal Amount);
public record SalesOrderDto(Guid Id, string SoNumber, string CustomerName, string? CustomerEmail, string? CustomerPhone,
    string Status, DateTime OrderDate, string? Notes, IReadOnlyList<SalesOrderLineDto> Lines);
public record CreateSoLineRequest(Guid ProductId, string ProductName, int Qty, decimal UnitPrice);
public record CreateSalesOrderRequest(string CustomerName, string? CustomerEmail, string? CustomerPhone, string? Notes, List<CreateSoLineRequest> Lines);

// Customer master
public record CustomerDto(Guid Id, string Name, string? Email, string? Phone, string? ContactPerson, string? Address, bool IsActive, DateTime CreatedAt);
public record CreateCustomerRequest(string Name, string? Email, string? Phone, string? ContactPerson, string? Address);
public record UpdateCustomerRequest(string Name, string? Email, string? Phone, string? ContactPerson, string? Address);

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

    // Customer invoices (AR)
    Task<IReadOnlyList<CustomerInvoiceDto>> GetInvoices(CancellationToken ct);
    Task<CustomerInvoiceDto?> GetInvoice(Guid id, CancellationToken ct);
    Task<Guid> CreateInvoice(Guid tenantId, CreateCustomerInvoiceRequest request, CancellationToken ct);
    Task RecordInvoicePayment(Guid id, RecordInvoicePaymentRequest request, CancellationToken ct);
}
