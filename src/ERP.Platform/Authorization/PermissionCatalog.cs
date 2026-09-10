using ERP.Platform.Subscriptions;

namespace ERP.Platform.Authorization;

// The full set of permission codes this system understands, for rendering a
// grant/revoke UI (Role Permissions manager) without hand-maintaining a second
// list that could drift from PlanCatalog — §3.2's "no real permission catalog
// table yet" gap, worked around the same way PlanCatalog already does.
public static class PermissionCatalog
{
    public static IReadOnlyList<string> All { get; } = PlanCatalog.Plans.Values
        .SelectMany(p => p.PermissionCodes)
        .Distinct()
        .OrderBy(code => code, StringComparer.Ordinal)
        .ToList();

    // Group is the part before the dot ("Employee.Create" -> "Employee") — used to
    // cluster checkboxes on the Role Permissions page the way ERPNext groups by
    // Document Type.
    public static string GroupOf(string permissionCode)
    {
        var dotIndex = permissionCode.IndexOf('.');
        return dotIndex < 0 ? permissionCode : permissionCode[..dotIndex];
    }
}
