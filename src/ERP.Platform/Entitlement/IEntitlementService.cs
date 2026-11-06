namespace ERP.Platform.Entitlement;

// Backs the §3.4 enforcement chain: every module/permission check funnels through
// here so the rule stays enforced server-side regardless of what the UI shows.
public interface IEntitlementService
{
    Task<bool> HasModule(Guid organisationId, string moduleCode, CancellationToken cancellationToken);
    Task<bool> HasPermission(Guid userId, Guid organisationId, string permissionCode, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> GetActiveModules(Guid organisationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> GetUserPermissions(Guid userId, Guid organisationId, CancellationToken cancellationToken);
}
