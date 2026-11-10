using ERP.Platform.Authorization;
using ERP.Platform.Persistence;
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

    // Returns module codes from the UserModuleAccess table.
    // Falls back to permission-based derivation for users whose module access
    // has never been explicitly configured (backwards compatibility).
    public async Task<IReadOnlyList<string>> GetUserModuleAccess(
        Guid organisationId, Guid userId, CancellationToken cancellationToken)
    {
        var explicit_ = await _db.UserModuleAccess
            .Where(m => m.UserId == userId && m.OrganisationId == organisationId)
            .Select(m => m.ModuleCode)
            .ToListAsync(cancellationToken);

        if (explicit_.Count > 0)
            return explicit_;

        // No explicit access configured — derive from role permissions (legacy behaviour)
        var userPerms = await _db.UserRoles
            .Where(ur => ur.UserId == userId && ur.OrganisationId == organisationId)
            .Join(_db.RolePermissions, ur => ur.RoleId, rp => rp.RoleId, (_, rp) => rp.PermissionCode)
            .Distinct()
            .ToListAsync(cancellationToken);

        var permSet = userPerms.ToHashSet();

        if (permSet.Contains("*"))
            return ModulePermissionMap.ByModule.Keys.ToList();

        var accessible = new List<string>();
        foreach (var (moduleCode, codes) in ModulePermissionMap.ByModule)
            if (codes.Any(c => permSet.Contains(c)))
                accessible.Add(moduleCode);

        return accessible;
    }

    // Stores the selected module codes in the UserModuleAccess table.
    // Does NOT touch the user's role or any permissions — the admin manages
    // those independently through the Roles UI.
    public async Task SetUserModuleAccess(
        Guid organisationId, Guid userId, IEnumerable<string> moduleCodes, CancellationToken cancellationToken)
    {
        var selectedModules = moduleCodes.ToHashSet();

        var existing = await _db.UserModuleAccess
            .Where(m => m.UserId == userId && m.OrganisationId == organisationId)
            .ToListAsync(cancellationToken);

        _db.UserModuleAccess.RemoveRange(existing);

        foreach (var moduleCode in selectedModules)
            _db.UserModuleAccess.Add(UserModuleAccess.Create(userId, organisationId, moduleCode));

        await _db.SaveChangesAsync(cancellationToken);
    }
}
