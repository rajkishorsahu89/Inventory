using ERP.BuildingBlocks.Domain;
using ERP.Platform.Authorization;
using ERP.Platform.Persistence;
using ERP.Platform.Subscriptions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Users;

// Coarse "which modules can this user see?" — one primary permission code per
// module. Granting it is enough for the module tile to appear on the desktop
// and the sidebar to filter correctly; fine-grained page permissions within a
// module are still managed through roles in the Roles UI.
public static class ModulePermissionMap
{
    public static readonly IReadOnlyDictionary<string, string[]> ByModule = new Dictionary<string, string[]>
    {
        ["HR"]            = ["ESS.View", "Employee.View", "Attendance.View", "Leave.View", "Holiday.View", "Survey.View", "Recruitment.View", "Goal.ManageOwn", "Review.Acknowledge"],
        ["PAYROLL"]       = ["Payroll.View", "SalaryStructure.View", "Tax.View", "TaxDeclaration.View", "Loan.View", "Reimbursement.View", "Bonus.View"],
        ["BENEFITS"]      = ["Pf.View", "Esi.View", "Insurance.View"],
        ["CRM"]           = ["Lead.View", "Contact.View", "Opportunity.View"],
        ["PROJECTS"]      = ["Project.View"],
        ["INVENTORY"]     = ["Inventory.View"],
        ["PURCHASING"]    = ["Purchasing.View"],
        ["SALES"]         = ["Sales.View"],
        ["QUALITY"]       = ["Quality.View"],
        ["FINANCE"]       = ["Finance.View"],
        ["PRODUCTION"]    = ["Production.View"],
        ["POS"]           = ["Pos.View"],
        ["ASSETS"]        = ["FixedAsset.View"],
        ["CONTRACTS"]     = ["Contract.View"],
        ["MAINTENANCE"]   = ["Maintenance.View"],
        ["SUBSCRIPTIONS"] = ["Subscription.View"],
        ["WORKFLOWS"]     = ["Workflow.View"],
    };

    // Returns the first (primary) permission code for a module — the one that
    // controls whether the module tile appears on the desktop.
    public static string? PrimaryPermission(string moduleCode)
        => ByModule.TryGetValue(moduleCode, out var codes) && codes.Length > 0 ? codes[0] : null;
}

public interface IModuleAccessService
{
    Task<IReadOnlyList<string>> GetUserModuleAccess(Guid organisationId, Guid userId, CancellationToken cancellationToken);
    Task SetUserModuleAccess(Guid organisationId, Guid userId, IEnumerable<string> moduleCodes, CancellationToken cancellationToken);
}

public class ModuleAccessService : IModuleAccessService
{
    private readonly PlatformDbContext _db;

    public ModuleAccessService(PlatformDbContext db) => _db = db;

    // Returns module codes the user can currently access, based on their role's
    // permission codes matched against ModulePermissionMap.
    public async Task<IReadOnlyList<string>> GetUserModuleAccess(
        Guid organisationId, Guid userId, CancellationToken cancellationToken)
    {
        var userPerms = await _db.UserRoles
            .Where(ur => ur.UserId == userId && ur.OrganisationId == organisationId)
            .Join(_db.RolePermissions, ur => ur.RoleId, rp => rp.RoleId, (_, rp) => rp.PermissionCode)
            .Distinct()
            .ToListAsync(cancellationToken);

        var permSet = userPerms.ToHashSet();

        // Admin role shortcut: if user holds '*' or any primary permission from
        // ALL mapped modules, treat them as having full access.
        if (permSet.Contains("*"))
            return ModulePermissionMap.ByModule.Keys.ToList();

        var accessible = new List<string>();
        foreach (var (moduleCode, codes) in ModulePermissionMap.ByModule)
            if (codes.Any(c => permSet.Contains(c)))
                accessible.Add(moduleCode);

        return accessible;
    }

    // Swaps the user to a per-user "Custom" role that holds exactly:
    //   - the ESS base permissions (self-service: leave, payslips, etc.)
    //   - all permission codes for the selected modules
    // If the user is currently on a system role (Admin / Employee / Manager),
    // a new custom role is created for them. If they already have a custom role
    // from a previous call, that same role is reused and its permissions replaced.
    public async Task SetUserModuleAccess(
        Guid organisationId, Guid userId, IEnumerable<string> moduleCodes, CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(
            u => u.Id == userId && u.OrganisationId == organisationId, cancellationToken)
            ?? throw new DomainException("User not found.");

        var selectedModules = moduleCodes.ToHashSet();

        // Build the target permission set: ESS base + selected module permissions
        var targetPerms = new HashSet<string>(PlanCatalog.EmployeeRolePermissionCodes);
        foreach (var module in selectedModules)
            if (ModulePermissionMap.ByModule.TryGetValue(module, out var codes))
                foreach (var code in codes)
                    targetPerms.Add(code);

        // Find the user's current role
        var currentUserRole = await _db.UserRoles
            .FirstOrDefaultAsync(ur => ur.UserId == userId && ur.OrganisationId == organisationId, cancellationToken);

        Role customRole;

        if (currentUserRole is not null)
        {
            var currentRole = await _db.Roles.Include(r => r.Permissions)
                .SingleOrDefaultAsync(r => r.Id == currentUserRole.RoleId, cancellationToken);

            if (currentRole is not null && !currentRole.IsSystem)
            {
                // Reuse the existing custom role — clear and re-grant
                customRole = currentRole;
                var toRemove = customRole.Permissions.ToList();
                foreach (var p in toRemove)
                    _db.RolePermissions.Remove(p);
                await _db.SaveChangesAsync(cancellationToken);

                // Reload with cleared permissions
                customRole = await _db.Roles.Include(r => r.Permissions)
                    .SingleAsync(r => r.Id == currentRole.Id, cancellationToken);
            }
            else
            {
                // User is on a system role — create a fresh custom role
                customRole = Role.Create(organisationId, $"Custom ({user.FirstName} {user.LastName})");
                _db.Roles.Add(customRole);

                // Move the user to the new custom role
                _db.UserRoles.Remove(currentUserRole);
                _db.UserRoles.Add(UserRole.Assign(userId, customRole.Id, organisationId));
            }
        }
        else
        {
            // User has no role yet — create a custom role and assign
            customRole = Role.Create(organisationId, $"Custom ({user.FirstName} {user.LastName})");
            _db.Roles.Add(customRole);
            _db.UserRoles.Add(UserRole.Assign(userId, customRole.Id, organisationId));
        }

        // Grant the computed permission set
        foreach (var code in targetPerms)
        {
            var perm = customRole.Grant(code);
            if (perm is not null)
                _db.RolePermissions.Add(perm);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
