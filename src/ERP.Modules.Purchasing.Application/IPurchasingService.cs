namespace ERP.Modules.Purchasing.Application;

public record SupplierDto(Guid Id, string Name, string? Email, string? Phone, string? ContactPerson, string? Address, double? AverageRating = null, int RatingCount = 0);

public record SupplierRatingDto(Guid Id, Guid SupplierId, string SupplierName, Guid? GrnId, string GrnNumber, int Score, string? Comment, DateTime RatedAt);
public record CreateSupplierRatingRequest(Guid SupplierId, string SupplierName, Guid? GrnId, string GrnNumber, int Score, string? Comment);

public record PaymentScheduleDto(Guid Id, Guid? InvoiceId, string InvoiceNumber, Guid SupplierId, string SupplierName, DateTime ScheduledDate, decimal Amount, string Status, string? Notes, DateTime CreatedAt);
public record CreatePaymentScheduleRequest(Guid? InvoiceId, string InvoiceNumber, Guid SupplierId, string SupplierName, DateTime ScheduledDate, decimal Amount, string? Notes);

public record PurchaseBudgetDto(Guid Id, int Year, int Month, decimal BudgetAmount, string? Notes);
public record PurchaseBudgetActualDto(int Month, string MonthName, decimal BudgetAmount, decimal ActualAmount, decimal Variance);
public record PurchaseBudgetSummaryDto(int Year, IReadOnlyList<PurchaseBudgetActualDto> Months, decimal TotalBudget, decimal TotalActual);
public record CreatePurchaseBudgetRequest(int Year, int Month, decimal BudgetAmount, string? Notes);

public record SupplierInvoiceDto(Guid Id, Guid PoId, string PoNumber, Guid SupplierId, string SupplierName,
    string InvoiceNumber, DateTime InvoiceDate, DateTime? DueDate, decimal TotalAmount, decimal AmountPaid, string Status, string? Notes,
    string? AttachmentFileName = null, decimal SubTotal = 0m, decimal TaxAmount = 0m, decimal CgstAmount = 0m, decimal SgstAmount = 0m, decimal IgstAmount = 0m, string? PaymentTerms = null);
public record CreateSupplierInvoiceRequest(Guid PoId, string InvoiceNumber, DateTime InvoiceDate, DateTime? DueDate, decimal TotalAmount, string? Notes, string? PaymentTerms = null);
public record RecordPaymentRequest(decimal Amount);
public record CreateSupplierRequest(string Name, string? Email, string? Phone, string? ContactPerson, string? Address);
public record UpdateSupplierRequest(string Name, string? Email, string? Phone, string? ContactPerson, string? Address);

public record PurchaseOrderLineDto(Guid Id, Guid ProductId, string ProductName, int OrderedQty, int ReceivedQty, decimal UnitPrice, decimal TaxRatePercent = 0m);
public record PurchaseOrderDto(Guid Id, string PoNumber, Guid SupplierId, string SupplierName, string Status,
    DateTime OrderDate, DateTime? ExpectedDate, string? Notes, IReadOnlyList<PurchaseOrderLineDto> Lines,
    string Currency = "INR", decimal ExchangeRate = 1m);

public record CreatePoLineRequest(Guid ProductId, string ProductName, int OrderedQty, decimal UnitPrice, decimal TaxRatePercent = 0m);
public record CreatePurchaseOrderRequest(Guid SupplierId, string SupplierName, DateTime? ExpectedDate, string? Notes, List<CreatePoLineRequest> Lines, string Currency = "INR", decimal ExchangeRate = 1m);

public record PurchaseRfqLineDto(Guid Id, Guid ProductId, string ProductName, int Qty, decimal? UnitPrice);
public record PurchaseRfqDto(Guid Id, string RfqNumber, Guid SupplierId, string SupplierName, DateTime RfqDate, DateTime? ExpiryDate, string Status, string? Notes, IReadOnlyList<PurchaseRfqLineDto> Lines);
public record CreateRfqLineRequest(Guid ProductId, string ProductName, int Qty, decimal? UnitPrice);
public record CreateRfqRequest(Guid SupplierId, string SupplierName, DateTime? ExpiryDate, string? Notes, List<CreateRfqLineRequest> Lines);

public record GrnLineDto(Guid Id, Guid PoLineId, Guid ProductId, string ProductName, int ReceivedQty, decimal UnitPrice, decimal LineTotal);
public record GrnDto(Guid Id, string GrnNumber, Guid PurchaseOrderId, string PoNumber, Guid SupplierId, string SupplierName, DateTime ReceivedDate, string Status, string? Notes, IReadOnlyList<GrnLineDto> Lines, decimal TotalValue);
public record CreateGrnLineRequest(Guid PoLineId, Guid ProductId, string ProductName, int ReceivedQty, decimal UnitPrice);
public record CreateGrnRequest(Guid PurchaseOrderId, DateTime? ReceivedDate, string? Notes, List<CreateGrnLineRequest> Lines);
public record ThreeWayMatchDto(string PoNumber, decimal PoValue, decimal GrnValue, decimal InvoiceValue, bool IsMatched, decimal Variance);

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

    // RFQs
    Task<IReadOnlyList<PurchaseRfqDto>> GetRfqs(CancellationToken ct);
    Task<PurchaseRfqDto?> GetRfq(Guid id, CancellationToken ct);
    Task<Guid> CreateRfq(Guid tenantId, CreateRfqRequest request, CancellationToken ct);
    Task SendRfq(Guid id, CancellationToken ct);
    Task MarkRfqReceived(Guid id, CancellationToken ct);
    Task<Guid> ConvertRfqToOrder(Guid id, CancellationToken ct);
    Task CancelRfq(Guid id, CancellationToken ct);

    // Supplier invoices (AP)
    Task<IReadOnlyList<SupplierInvoiceDto>> GetInvoices(CancellationToken ct);
    Task<SupplierInvoiceDto?> GetInvoice(Guid id, CancellationToken ct);
    Task<Guid> CreateInvoice(Guid tenantId, CreateSupplierInvoiceRequest request, CancellationToken ct);
    Task RecordInvoicePayment(Guid id, RecordPaymentRequest request, CancellationToken ct);
    Task AttachInvoiceFile(Guid id, Stream content, string fileName, string contentType, CancellationToken ct);
    Task<(Stream Content, string FileName, string ContentType)> GetInvoiceAttachment(Guid id, CancellationToken ct);

    // GRN
    Task<IReadOnlyList<GrnDto>> GetGrns(CancellationToken ct);
    Task<GrnDto?> GetGrn(Guid id, CancellationToken ct);
    Task<Guid> CreateGrn(Guid tenantId, CreateGrnRequest request, CancellationToken ct);
    Task ConfirmGrn(Guid id, CancellationToken ct);
    Task<ThreeWayMatchDto?> GetThreeWayMatch(Guid poId, CancellationToken ct);

    // AP Aging
    Task<ApAgingDto> GetApAging(CancellationToken ct);

    // Debit Notes (Purchase Returns)
    Task<IReadOnlyList<DebitNoteDto>> GetDebitNotes(CancellationToken ct);
    Task<Guid> CreateDebitNote(Guid tenantId, CreateDebitNoteRequest request, CancellationToken ct);
    Task ApproveDebitNote(Guid id, CancellationToken ct);

    // Purchase Requisitions
    Task<IReadOnlyList<RequisitionDto>> GetRequisitions(CancellationToken ct);
    Task<RequisitionDto?> GetRequisition(Guid id, CancellationToken ct);
    Task<Guid> CreateRequisition(Guid tenantId, CreateRequisitionRequest request, CancellationToken ct);
    Task SubmitRequisition(Guid id, CancellationToken ct);
    Task ApproveRequisition(Guid id, CancellationToken ct);
    Task RejectRequisition(Guid id, string reason, CancellationToken ct);
    Task<Guid> ConvertRequisitionToPo(Guid id, CancellationToken ct);

    // Supplier Ratings
    Task<IReadOnlyList<SupplierRatingDto>> GetSupplierRatings(Guid supplierId, CancellationToken ct);
    Task RateSupplier(Guid tenantId, CreateSupplierRatingRequest request, CancellationToken ct);

    // Payment Schedules
    Task<IReadOnlyList<PaymentScheduleDto>> GetPaymentSchedules(CancellationToken ct);
    Task<Guid> CreatePaymentSchedule(Guid tenantId, CreatePaymentScheduleRequest request, CancellationToken ct);
    Task MarkSchedulePaid(Guid id, CancellationToken ct);
    Task CancelPaymentSchedule(Guid id, CancellationToken ct);

    // Purchase Budgets
    Task<IReadOnlyList<PurchaseBudgetDto>> GetBudgets(int year, CancellationToken ct);
    Task<PurchaseBudgetSummaryDto> GetBudgetSummary(int year, CancellationToken ct);
    Task<Guid> CreateBudget(Guid tenantId, CreatePurchaseBudgetRequest request, CancellationToken ct);
    Task UpdateBudget(Guid id, decimal amount, string? notes, CancellationToken ct);
    Task DeleteBudget(Guid id, CancellationToken ct);

    // PO Acknowledgement
    Task AcknowledgePo(Guid id, string? note, CancellationToken ct);

    // Landed Costs
    Task<IReadOnlyList<LandedCostDto>> GetLandedCosts(Guid poId, CancellationToken ct);
    Task<LandedCostSummaryDto> GetLandedCostSummary(Guid poId, CancellationToken ct);
    Task<Guid> AddLandedCost(Guid tenantId, CreateLandedCostRequest request, CancellationToken ct);
    Task UpdateLandedCost(Guid id, UpdateLandedCostRequest request, CancellationToken ct);
    Task DeleteLandedCost(Guid id, CancellationToken ct);
}

public record ApAgingBucketDto(string Bucket, int Count, decimal TotalOutstanding);
public record ApAgingDto(DateTime AsOf, IReadOnlyList<ApAgingBucketDto> Buckets, decimal GrandTotal);

public record DebitNoteDto(Guid Id, string DebitNoteNumber, Guid? InvoiceId, string? InvoiceNumber,
    string SupplierName, DateTime DebitNoteDate, decimal Amount, string Reason, string Status, DateTime CreatedAt);
public record CreateDebitNoteRequest(Guid? InvoiceId, string SupplierName, DateTime DebitNoteDate, decimal Amount, string Reason);

// Purchase Requisitions
public record RequisitionLineDto(Guid Id, Guid? ProductId, string ProductName, int Qty, decimal EstimatedUnitPrice, string? Notes);
public record RequisitionDto(Guid Id, string ReqNumber, string RequestedBy, string Department, DateTime RequestDate, string Status, string? Notes, string? RejectionReason, decimal TotalEstimated, DateTime CreatedAt, IReadOnlyList<RequisitionLineDto> Lines);
public record CreateRequisitionLineRequest(Guid? ProductId, string ProductName, int Qty, decimal EstimatedUnitPrice, string? Notes);
public record CreateRequisitionRequest(string RequestedBy, string Department, string? Notes, List<CreateRequisitionLineRequest> Lines);

// Landed Costs
public record LandedCostDto(Guid Id, Guid PoId, string PoNumber, string CostType, decimal Amount, string AllocationMethod, string? Notes, DateTime CreatedAt);
public record LandedCostLineAllocation(Guid ProductId, string ProductName, decimal AllocatedAmount);
public record LandedCostSummaryDto(Guid PoId, string PoNumber, decimal TotalPoValue, decimal TotalLandedCosts, IReadOnlyList<LandedCostLineAllocation> LineAllocations);
public record CreateLandedCostRequest(Guid PoId, string CostType, decimal Amount, string AllocationMethod, string? Notes);
public record UpdateLandedCostRequest(string CostType, decimal Amount, string AllocationMethod, string? Notes);
