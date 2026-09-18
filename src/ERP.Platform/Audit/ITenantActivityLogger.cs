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
    Task<IReadOnlyList<TenantActivityLogEntryDto>> GetRecent(Guid tenantId, int take, CancellationToken cancellationToken);
}
