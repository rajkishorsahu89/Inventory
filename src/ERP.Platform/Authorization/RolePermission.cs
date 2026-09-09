namespace ERP.Platform.Authorization;

public class RolePermission
{
    public Guid Id { get; private set; }
    public Guid RoleId { get; private set; }
    public string PermissionCode { get; private set; } = null!;

    private RolePermission()
    {
        // EF Core
    }

    internal static RolePermission Create(Guid roleId, string permissionCode)
        => new()
        {
            Id = Guid.NewGuid(),
            RoleId = roleId,
            PermissionCode = permissionCode
        };
}
