namespace ERP.Modules.Subscriptions.Application;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record SubscriptionPlanDto(
    Guid Id, string Name, string? Description, string BillingCycle,
    decimal Price, int TrialDays, bool IsActive, DateTime CreatedAt);

public record SubscriptionDto(
    Guid Id, Guid? CustomerId, string CustomerName, string CustomerEmail,
    Guid PlanId, string PlanName, string BillingCycle, decimal Price,
    string Status, DateTime StartDate, DateTime CurrentPeriodEnd,
    DateTime? TrialEndsAt, DateTime? CancelledAt, DateTime CreatedAt);

public record SubscriptionHistoryEntryDto(
    Guid Id, string Event, string? Description, string? CreatedBy, DateTime CreatedAt);

public record SubscriptionPaymentDto(
    Guid Id, Guid SubscriptionId, decimal Amount, string BillingPeriod,
    DateTime? PaidAt, string Status, string? Method, string? Notes, DateTime CreatedAt);

// ── Requests ──────────────────────────────────────────────────────────────────

public record CreatePlanRequest(string Name, string? Description, string BillingCycle, decimal Price, int TrialDays);
public record UpdatePlanRequest(string Name, string? Description, string BillingCycle, decimal Price, int TrialDays);
public record CreateSubscriptionRequest(Guid? CustomerId, string CustomerName, string CustomerEmail, Guid PlanId);
public record RecordPaymentRequest(decimal Amount, string BillingPeriod, DateTime PaidAt, string Method, string? Notes);

// ── Interface ─────────────────────────────────────────────────────────────────

public interface ISubscriptionsService
{
    // Plans
    Task<IReadOnlyList<SubscriptionPlanDto>> GetPlans(CancellationToken ct);
    Task<Guid> CreatePlan(Guid tenantId, CreatePlanRequest request, CancellationToken ct);
    Task UpdatePlan(Guid id, UpdatePlanRequest request, CancellationToken ct);
    Task TogglePlan(Guid id, CancellationToken ct);
    Task DeletePlan(Guid id, CancellationToken ct);

    // Subscriptions
    Task<IReadOnlyList<SubscriptionDto>> GetSubscriptions(CancellationToken ct);
    Task<SubscriptionDto?> GetSubscription(Guid id, CancellationToken ct);
    Task<Guid> CreateSubscription(Guid tenantId, CreateSubscriptionRequest request, CancellationToken ct);
    Task CancelSubscription(Guid id, CancellationToken ct);
    Task PauseSubscription(Guid id, CancellationToken ct);
    Task ResumeSubscription(Guid id, CancellationToken ct);

    // History
    Task<IReadOnlyList<SubscriptionHistoryEntryDto>> GetHistory(Guid subscriptionId, CancellationToken ct);
    Task AddHistory(Guid tenantId, Guid subscriptionId, string @event, string? description, string? createdBy, CancellationToken ct);

    // Payments
    Task<IReadOnlyList<SubscriptionPaymentDto>> GetPayments(Guid subscriptionId, CancellationToken ct);
    Task RecordPayment(Guid tenantId, Guid subscriptionId, RecordPaymentRequest request, CancellationToken ct);
    Task CreatePendingPayment(Guid tenantId, Guid subscriptionId, decimal amount, string billingPeriod, CancellationToken ct);

    // Billing worker
    Task<IReadOnlyList<SubscriptionDto>> GetDueForBilling(DateTime now, CancellationToken ct);
    Task AdvanceBillingPeriod(Guid id, CancellationToken ct);
}
