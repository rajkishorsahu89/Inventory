using ERP.Platform.Authorization;
using ERP.Platform.Organisations;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Entitlement;

// Development-only convenience used by ERP.Api's /api/dev/token endpoint so a fresh
// token is immediately entitled, without hand-seeding the database first. Never
// referenced outside Development (see ERP.Api/DevTokenEndpoint.cs).
public class DevTenantSeeder
{
    private readonly PlatformDbContext _db;

    public DevTenantSeeder(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task EnsureDevTenant(
        Guid organisationId,
        Guid userId,
        string moduleCode,
        IReadOnlyList<string> permissionCodes,
        CancellationToken cancellationToken)
    {
        var organisation = await _db.Organisations.FindAsync([organisationId], cancellationToken);
        if (organisation is null)
        {
            organisation = Organisation.CreateWithId(organisationId, "Dev Organisation");
            _db.Organisations.Add(organisation);
        }

        var moduleEntitlement = await _db.OrganisationModules.SingleOrDefaultAsync(
            m => m.OrganisationId == organisationId && m.ModuleCode == moduleCode, cancellationToken);
        if (moduleEntitlement is null)
        {
            _db.OrganisationModules.Add(OrganisationModule.Activate(organisationId, moduleCode));
        }

        var role = await _db.Roles.SingleOrDefaultAsync(
            r => r.OrganisationId == organisationId && r.Name == "Dev Admin", cancellationToken);
        if (role is null)
        {
            role = Role.Create(organisationId, "Dev Admin");
            foreach (var permission in permissionCodes)
                role.Grant(permission);
            _db.Roles.Add(role);
        }

        var alreadyAssigned = await _db.UserRoles.AnyAsync(
            ur => ur.UserId == userId && ur.RoleId == role.Id, cancellationToken);
        if (!alreadyAssigned)
        {
            _db.UserRoles.Add(UserRole.Assign(userId, role.Id, organisationId));
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
