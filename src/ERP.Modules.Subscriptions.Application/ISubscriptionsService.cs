namespace ERP.Modules.Subscriptions.Application;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record SubscriptionPlanDto(
    Guid Id, string Name, string? Description, string BillingCycle,
    decimal Price, int TrialDays, bool IsActive, DateTime CreatedAt);

public record SubscriptionDto(
    Guid Id, Guid TenantId, Guid? CustomerId, string CustomerName, string CustomerEmail,
    Guid PlanId, string PlanName, string BillingCycle, decimal Price,
    string Status, DateTime StartDate, DateTime CurrentPeriodEnd,
    DateTime? TrialEndsAt, DateTime? CancelledAt, DateTime CreatedAt,
    Guid? PreviousPlanId = null, string? PreviousPlanName = null, DateTime? PlanChangedAt = null,
    string? SelfServiceToken = null);

public record SubscriptionHistoryEntryDto(
    Guid Id, string Event, string? Description, string? CreatedBy, DateTime CreatedAt);

public record SubscriptionPaymentDto(
    Guid Id, Guid SubscriptionId, decimal Amount, string BillingPeriod,
    DateTime? PaidAt, string Status, string? Method, string? Notes, DateTime CreatedAt,
    int FailedAttempts = 0, DateTime? NextRetryAt = null, string? DunningStatus = null,
    string? GatewayPaymentId = null, string? GatewayProvider = null);

public record SubscriptionDunningLogDto(
    Guid Id, Guid PaymentId, int AttemptNumber, DateTime AttemptedAt,
    string Status, string? ErrorMessage, string? GatewayProvider);

public record SubscriptionRevenueEntryDto(
    Guid Id, Guid SubscriptionId, DateTime PeriodStart, DateTime PeriodEnd,
    decimal TotalAmount, decimal RecognizedAmount, decimal DeferredAmount,
    string Status, DateTime? RecognizedAt, DateTime? PostedAt, DateTime CreatedAt);

// ── Requests ──────────────────────────────────────────────────────────────────

public record CreatePlanRequest(string Name, string? Description, string BillingCycle, decimal Price, int TrialDays);
public record UpdatePlanRequest(string Name, string? Description, string BillingCycle, decimal Price, int TrialDays);
public record CreateSubscriptionRequest(Guid? CustomerId, string CustomerName, string CustomerEmail, Guid PlanId);
public record RecordPaymentRequest(decimal Amount, string BillingPeriod, DateTime PaidAt, string Method, string? Notes);
public record ChangePlanRequest(Guid NewPlanId, string Effective = "Immediate");
public record CreateSupportTicketRequest(string Subject, string Description, string Priority = "Medium");
public record UpdateTicketStatusRequest(string Status, string? Resolution = null);
public record AddTicketCommentRequest(string Body, string AuthorName, string AuthorType);
public record PostCommentBody(string Body);
public record TicketCommentDto(Guid Id, Guid TicketId, string Body, string AuthorName, string AuthorType, DateTime CreatedAt);

public record SubscriptionSupportTicketDto(
    Guid Id, Guid SubscriptionId, string CustomerName, string CustomerEmail,
    string Subject, string Description, string Status, string Priority,
    string? Resolution, DateTime CreatedAt, DateTime UpdatedAt);

// ── Interface ─────────────────────────────────────────────────────────────────

public interface ISubscriptionsService
{
    // Plans
    Task<IReadOnlyList<SubscriptionPlanDto>> GetPlans(CancellationToken ct);
    Task<IReadOnlyList<SubscriptionPlanDto>> GetPlansByTenant(Guid tenantId, CancellationToken ct);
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
    Task ChangePlan(Guid id, Guid tenantId, ChangePlanRequest request, CancellationToken ct);
    Task<SubscriptionDto?> GetSubscriptionByToken(string token, CancellationToken ct);
    Task<IReadOnlyList<SubscriptionDto>> GetSubscriptionsByEmail(string email, CancellationToken ct);
    Task RotateSelfServiceToken(Guid id, CancellationToken ct);

    // History
    Task<IReadOnlyList<SubscriptionHistoryEntryDto>> GetHistory(Guid subscriptionId, CancellationToken ct);
    Task AddHistory(Guid tenantId, Guid subscriptionId, string @event, string? description, string? createdBy, CancellationToken ct);

    // Payments
    Task<IReadOnlyList<SubscriptionPaymentDto>> GetPayments(Guid subscriptionId, CancellationToken ct);
    Task RecordPayment(Guid tenantId, Guid subscriptionId, RecordPaymentRequest request, CancellationToken ct);
    Task CreatePendingPayment(Guid tenantId, Guid subscriptionId, decimal amount, string billingPeriod, CancellationToken ct);

    // Dunning
    Task RetryFailedPayment(Guid paymentId, CancellationToken ct);
    Task<IReadOnlyList<SubscriptionPaymentDto>> GetDunningQueue(CancellationToken ct);
    Task<IReadOnlyList<SubscriptionDunningLogDto>> GetDunningLogs(Guid paymentId, CancellationToken ct);

    // Revenue recognition
    Task GenerateRevenueEntries(Guid tenantId, CancellationToken ct);
    Task<IReadOnlyList<SubscriptionRevenueEntryDto>> GetRevenueEntries(Guid subscriptionId, CancellationToken ct);

    // Billing worker
    Task<IReadOnlyList<SubscriptionDto>> GetDueForBilling(DateTime now, CancellationToken ct);
    Task AdvanceBillingPeriod(Guid id, CancellationToken ct);

    // Support tickets
    Task<Guid> CreateSupportTicket(Guid tenantId, Guid subscriptionId, CreateSupportTicketRequest request, CancellationToken ct);
    Task UpdateSupportTicket(Guid id, CreateSupportTicketRequest request, CancellationToken ct);
    Task UpdateTicketStatus(Guid id, UpdateTicketStatusRequest request, CancellationToken ct);
    Task<SubscriptionSupportTicketDto?> GetTicket(Guid ticketId, CancellationToken ct);
    Task<IReadOnlyList<SubscriptionSupportTicketDto>> GetSupportTickets(Guid subscriptionId, CancellationToken ct);
    Task<IReadOnlyList<SubscriptionSupportTicketDto>> GetAllSupportTickets(CancellationToken ct);
    // Ticket comments
    Task<IReadOnlyList<TicketCommentDto>> GetTicketComments(Guid ticketId, CancellationToken ct);
    Task<Guid> AddTicketComment(Guid tenantId, Guid ticketId, AddTicketCommentRequest request, CancellationToken ct);
}
