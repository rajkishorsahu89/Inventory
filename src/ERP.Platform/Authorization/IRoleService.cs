namespace ERP.Platform.Authorization;

public interface IRoleService
{
    Task<IReadOnlyList<RoleSummary>> GetForOrganisation(Guid organisationId, CancellationToken cancellationToken);
    Task<Guid> Create(Guid organisationId, string name, CancellationToken cancellationToken);
    Task Grant(Guid organisationId, Guid roleId, string permissionCode, CancellationToken cancellationToken);
    Task Revoke(Guid organisationId, Guid roleId, string permissionCode, CancellationToken cancellationToken);
}
