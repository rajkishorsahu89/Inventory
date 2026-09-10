using ERP.BuildingBlocks.Domain;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Authorization;

public class RoleService : IRoleService
{
    private readonly PlatformDbContext _db;

    public RoleService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<RoleSummary>> GetForOrganisation(Guid organisationId, CancellationToken cancellationToken)
        => await _db.Roles
            .AsNoTracking()
            .Where(r => r.OrganisationId == organisationId)
            .OrderBy(r => r.Name)
            .Select(r => new RoleSummary(r.Id, r.Name, r.Permissions.Select(p => p.PermissionCode).ToList()))
            .ToListAsync(cancellationToken);

    public async Task<Guid> Create(Guid organisationId, string name, CancellationToken cancellationToken)
    {
        if (await _db.Roles.AnyAsync(r => r.OrganisationId == organisationId && r.Name == name, cancellationToken))
            throw new DomainException($"A role named '{name}' already exists.");

        var role = Role.Create(organisationId, name);
        _db.Roles.Add(role);
        await _db.SaveChangesAsync(cancellationToken);

        return role.Id;
    }

    public async Task Grant(Guid organisationId, Guid roleId, string permissionCode, CancellationToken cancellationToken)
    {
        if (!PermissionCatalog.All.Contains(permissionCode))
            throw new DomainException($"'{permissionCode}' is not a recognised permission code.");

        var role = await GetOwnedRole(organisationId, roleId, cancellationToken);
        var granted = role.Grant(permissionCode);
        if (granted is not null)
            _db.RolePermissions.Add(granted);

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task Revoke(Guid organisationId, Guid roleId, string permissionCode, CancellationToken cancellationToken)
    {
        var role = await GetOwnedRole(organisationId, roleId, cancellationToken);
        var revoked = role.Revoke(permissionCode);
        if (revoked is not null)
            _db.RolePermissions.Remove(revoked);

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Role> GetOwnedRole(Guid organisationId, Guid roleId, CancellationToken cancellationToken)
        => await _db.Roles.Include(r => r.Permissions).SingleOrDefaultAsync(r => r.Id == roleId && r.OrganisationId == organisationId, cancellationToken)
            ?? throw new DomainException("Role not found.");
}
