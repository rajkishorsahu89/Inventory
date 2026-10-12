namespace ERP.Modules.Purchasing.Application;

public record SupplierDto(Guid Id, string Name, string? Email, string? Phone, string? ContactPerson, string? Address);

public record SupplierInvoiceDto(Guid Id, Guid PoId, string PoNumber, Guid SupplierId, string SupplierName,
    string InvoiceNumber, DateTime InvoiceDate, DateTime? DueDate, decimal TotalAmount, decimal AmountPaid, string Status, string? Notes);
public record CreateSupplierInvoiceRequest(Guid PoId, string InvoiceNumber, DateTime InvoiceDate, DateTime? DueDate, decimal TotalAmount, string? Notes);
public record RecordPaymentRequest(decimal Amount);
public record CreateSupplierRequest(string Name, string? Email, string? Phone, string? ContactPerson, string? Address);
public record UpdateSupplierRequest(string Name, string? Email, string? Phone, string? ContactPerson, string? Address);

public record PurchaseOrderLineDto(Guid Id, Guid ProductId, string ProductName, int OrderedQty, int ReceivedQty, decimal UnitPrice);
public record PurchaseOrderDto(Guid Id, string PoNumber, Guid SupplierId, string SupplierName, string Status,
    DateTime OrderDate, DateTime? ExpectedDate, string? Notes, IReadOnlyList<PurchaseOrderLineDto> Lines);

public record CreatePoLineRequest(Guid ProductId, string ProductName, int OrderedQty, decimal UnitPrice);
public record CreatePurchaseOrderRequest(Guid SupplierId, string SupplierName, DateTime? ExpectedDate, string? Notes, List<CreatePoLineRequest> Lines);

public interface IPurchasingService
{
    Task<IReadOnlyList<SupplierDto>> GetSuppliers(CancellationToken ct);
    Task<Guid> CreateSupplier(Guid tenantId, CreateSupplierRequest request, CancellationToken ct);
    Task UpdateSupplier(Guid id, UpdateSupplierRequest request, CancellationToken ct);
    Task DeleteSupplier(Guid id, CancellationToken ct);

    Task<IReadOnlyList<PurchaseOrderDto>> GetOrders(CancellationToken ct);
    Task<PurchaseOrderDto?> GetOrder(Guid id, CancellationToken ct);
    Task<Guid> CreateOrder(Guid tenantId, CreatePurchaseOrderRequest request, CancellationToken ct);
    Task SubmitOrder(Guid id, CancellationToken ct);
    Task ApproveOrder(Guid id, CancellationToken ct);
    Task ReceiveOrder(Guid id, CancellationToken ct);
    Task CancelOrder(Guid id, CancellationToken ct);

    // Supplier invoices (AP)
    Task<IReadOnlyList<SupplierInvoiceDto>> GetInvoices(CancellationToken ct);
    Task<SupplierInvoiceDto?> GetInvoice(Guid id, CancellationToken ct);
    Task<Guid> CreateInvoice(Guid tenantId, CreateSupplierInvoiceRequest request, CancellationToken ct);
    Task RecordInvoicePayment(Guid id, RecordPaymentRequest request, CancellationToken ct);
}
