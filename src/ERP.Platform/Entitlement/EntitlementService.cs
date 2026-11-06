using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Entitlement;

public class EntitlementService : IEntitlementService
{
    private readonly PlatformDbContext _db;

    public EntitlementService(PlatformDbContext db)
    {
        _db = db;
    }

    public Task<bool> HasModule(Guid organisationId, string moduleCode, CancellationToken cancellationToken)
        => _db.OrganisationModules.AnyAsync(
            m => m.OrganisationId == organisationId && m.ModuleCode == moduleCode && m.IsActive,
            cancellationToken);

    public Task<bool> HasPermission(Guid userId, Guid organisationId, string permissionCode, CancellationToken cancellationToken)
        => _db.UserRoles
            .Where(ur => ur.UserId == userId && ur.OrganisationId == organisationId)
            .Join(_db.RolePermissions, ur => ur.RoleId, rp => rp.RoleId, (ur, rp) => rp)
            .AnyAsync(rp => rp.PermissionCode == "*" || rp.PermissionCode == permissionCode, cancellationToken);

    public async Task<IReadOnlyList<string>> GetActiveModules(Guid organisationId, CancellationToken cancellationToken)
        => await _db.OrganisationModules
            .Where(m => m.OrganisationId == organisationId && m.IsActive)
            .Select(m => m.ModuleCode)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<string>> GetUserPermissions(Guid userId, Guid organisationId, CancellationToken cancellationToken)
        => await _db.UserRoles
            .Where(ur => ur.UserId == userId && ur.OrganisationId == organisationId)
            .Join(_db.RolePermissions, ur => ur.RoleId, rp => rp.RoleId, (ur, rp) => rp.PermissionCode)
            .Distinct()
            .ToListAsync(cancellationToken);
}
