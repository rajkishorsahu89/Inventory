namespace ERP.Platform.Authorization;

// §3.2's Roles/RolePermissions/UserRoles, simplified for Phase 1.
public class Role
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public string Name { get; private set; } = null!;

    private readonly List<RolePermission> _permissions = new();
    public IReadOnlyCollection<RolePermission> Permissions => _permissions;

    private Role()
    {
        // EF Core
    }

    public static Role Create(Guid organisationId, string name)
        => new()
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            Name = name
        };

    public void Grant(string permissionCode)
    {
        if (_permissions.Any(p => p.PermissionCode == permissionCode))
            return;

        _permissions.Add(RolePermission.Create(Id, permissionCode));
    }
}
