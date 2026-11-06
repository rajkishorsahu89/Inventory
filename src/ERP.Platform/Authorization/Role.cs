namespace ERP.Platform.Authorization;

// §3.2's Roles/RolePermissions/UserRoles, simplified for Phase 1.
public class Role
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public string Name { get; private set; } = null!;
    // System roles (Admin, Employee, Manager) are seeded at signup and must
    // not be deleted, since the permission guard and invite flow depend on them.
    public bool IsSystem { get; private set; }

    private readonly List<RolePermission> _permissions = new();
    public IReadOnlyCollection<RolePermission> Permissions => _permissions;

    private Role()
    {
        // EF Core
    }

    public static Role Create(Guid organisationId, string name, bool isSystem = false)
        => new()
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            Name = name,
            IsSystem = isSystem
        };

    // Returns the created row (or null if already granted) rather than just
    // mutating _permissions, so callers adding a permission to an *already
    // persisted* Role (RoleService.Grant) can hand it to the DbContext explicitly
    // instead of relying on EF's collection-fixup change detection to notice a
    // private-field collection mutated after the parent was loaded — that path
    // isn't exercised anywhere else in this codebase (every other HasMany
    // collection, e.g. PayrollRun.Items, only ever grows on a brand-new,
    // not-yet-saved aggregate) and threw DbUpdateConcurrencyException in practice.
    public RolePermission? Grant(string permissionCode)
    {
        if (_permissions.Any(p => p.PermissionCode == permissionCode))
            return null;

        var permission = RolePermission.Create(Id, permissionCode);
        _permissions.Add(permission);
        return permission;
    }

    public RolePermission? Revoke(string permissionCode)
    {
        var granted = _permissions.SingleOrDefault(p => p.PermissionCode == permissionCode);
        if (granted is not null)
            _permissions.Remove(granted);

        return granted;
    }
}
