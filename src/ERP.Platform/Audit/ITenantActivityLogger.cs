namespace ERP.Platform.Audit;

// Called from ERP.Api controllers, not from module Application-layer handlers —
// those can't reference ERP.Platform (see PayslipEmailSender's placement for the
// same reasoning), so logging a tenant's activity is cross-module orchestration
// that belongs at the API layer, right after the triggering command succeeds.
public interface ITenantActivityLogger
{
    Task Record(Guid tenantId, Guid userId, string action, string details, CancellationToken cancellationToken);
}

public record TenantActivityLogEntryDto(Guid Id, string Action, string Details, string ActorName, string ActorEmail, DateTime OccurredAt);

public interface ITenantActivityReadService
{
    Task<IReadOnlyList<TenantActivityLogEntryDto>> GetRecent(
        Guid tenantId, int take, int skip, DateOnly? from, DateOnly? to, string? action, Guid? actorUserId, CancellationToken cancellationToken);

    Task<int> GetCount(
        Guid tenantId, DateOnly? from, DateOnly? to, string? action, Guid? actorUserId, CancellationToken cancellationToken);

    // Powers the action-type filter dropdown — distinct actions this tenant has
    // actually recorded, not every action string ITenantActivityLogger.Record could
    // theoretically be called with, so the filter never offers a choice that would
    // always return zero rows.
    Task<IReadOnlyList<string>> GetDistinctActions(Guid tenantId, CancellationToken cancellationToken);
}
