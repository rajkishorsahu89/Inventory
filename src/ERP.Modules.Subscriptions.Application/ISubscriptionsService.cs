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

// ── Requests ──────────────────────────────────────────────────────────────────

public record CreatePlanRequest(string Name, string? Description, string BillingCycle, decimal Price, int TrialDays);
public record UpdatePlanRequest(string Name, string? Description, string BillingCycle, decimal Price, int TrialDays);

public record CreateSubscriptionRequest(
    Guid? CustomerId, string CustomerName, string CustomerEmail,
    Guid PlanId);

// ── Interface ─────────────────────────────────────────────────────────────────

public interface ISubscriptionsService
{
    Task<IReadOnlyList<SubscriptionPlanDto>> GetPlans(CancellationToken ct);
    Task<Guid> CreatePlan(Guid tenantId, CreatePlanRequest request, CancellationToken ct);
    Task UpdatePlan(Guid id, UpdatePlanRequest request, CancellationToken ct);
    Task TogglePlan(Guid id, CancellationToken ct);

    Task<IReadOnlyList<SubscriptionDto>> GetSubscriptions(CancellationToken ct);
    Task<SubscriptionDto?> GetSubscription(Guid id, CancellationToken ct);
    Task<Guid> CreateSubscription(Guid tenantId, CreateSubscriptionRequest request, CancellationToken ct);
    Task CancelSubscription(Guid id, CancellationToken ct);
    Task<IReadOnlyList<SubscriptionDto>> GetDueForBilling(DateTime now, CancellationToken ct);
    Task AdvanceBillingPeriod(Guid id, CancellationToken ct);
}
