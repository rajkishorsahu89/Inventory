namespace ERP.Platform.Billing;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record BillingPlanDto(
    string PlanCode,
    string DisplayName,
    string Description,
    decimal MonthlyPrice,
    decimal AnnualMonthlyPrice,
    int IncludedSeats,
    decimal ExtraSeatMonthlyPrice,
    string[] ModuleCodes,
    bool IsCurrentPlan);

public record AddOnDto(
    string ModuleCode,
    string DisplayName,
    decimal MonthlyPrice,
    bool IsSubscribed);

public record InvoiceDto(
    Guid Id,
    string InvoiceNumber,
    string Status,
    decimal AmountDue,
    decimal AmountPaid,
    DateTime PeriodStart,
    DateTime PeriodEnd,
    DateTime? PaidAt,
    DateTime CreatedAt);

public record BillingOverviewDto(
    string PlanCode,
    string PlanDisplayName,
    string SubscriptionStatus,
    DateTime? TrialEndsAt,
    DateTime? NextBillingDate,
    decimal MonthlyAmount,
    int ActiveAddOns,
    InvoiceDto? LastInvoice);

public record RazorpayOrderDto(
    string OrderId,
    long AmountPaise,
    string Currency,
    string KeyId);

// ── Requests ─────────────────────────────────────────────────────────────────

public record CreatePlanOrderRequest(string PlanCode, string BillingCycle); // Monthly | Annual
public record ConfirmPlanPaymentRequest(string RazorpayOrderId, string RazorpayPaymentId, string RazorpaySignature, string PlanCode);
public record ConfirmPaymentRequest(string RazorpayOrderId, string RazorpayPaymentId, string RazorpaySignature);
public record CreateAddOnOrderRequest(string ModuleCode);

// ── Interface ────────────────────────────────────────────────────────────────

public interface IBillingService
{
    Task<BillingOverviewDto> GetOverviewAsync(Guid organisationId);
    Task<IReadOnlyList<BillingPlanDto>> GetPlansAsync(Guid organisationId);
    Task<RazorpayOrderDto> CreatePlanOrderAsync(Guid organisationId, CreatePlanOrderRequest request);
    Task ConfirmPlanPaymentAsync(Guid organisationId, ConfirmPlanPaymentRequest request);
    Task<IReadOnlyList<AddOnDto>> GetAddOnsAsync(Guid organisationId);
    Task<RazorpayOrderDto> CreateAddOnOrderAsync(Guid organisationId, CreateAddOnOrderRequest request);
    Task ConfirmAddOnPaymentAsync(Guid organisationId, ConfirmPaymentRequest request, string moduleCode);
    Task DeactivateAddOnAsync(Guid organisationId, string moduleCode);
    Task<IReadOnlyList<InvoiceDto>> GetInvoicesAsync(Guid organisationId);
    Task HandleWebhookAsync(string payload, string signature);
    Task CancelSubscriptionAsync(Guid organisationId);
}
