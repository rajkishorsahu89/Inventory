using ERP.Platform.Authorization;
using Xunit;

namespace ERP.Platform.Tests;

public class RoleTests
{
    [Fact]
    public void Grant_AddsPermissionCode()
    {
        var role = Role.Create(Guid.NewGuid(), "Manager");

        role.Grant("Employee.View");

        Assert.Contains(role.Permissions, p => p.PermissionCode == "Employee.View");
    }

    [Fact]
    public void Grant_CalledTwiceWithSameCode_IsIdempotent()
    {
        var role = Role.Create(Guid.NewGuid(), "Manager");

        role.Grant("Employee.View");
        role.Grant("Employee.View");

        Assert.Single(role.Permissions, p => p.PermissionCode == "Employee.View");
    }

    [Fact]
    public void Revoke_WhenGranted_RemovesPermissionCode()
    {
        var role = Role.Create(Guid.NewGuid(), "Manager");
        role.Grant("Employee.View");

        role.Revoke("Employee.View");

        Assert.DoesNotContain(role.Permissions, p => p.PermissionCode == "Employee.View");
    }

    [Fact]
    public void Revoke_WhenNotGranted_DoesNothing()
    {
        var role = Role.Create(Guid.NewGuid(), "Manager");

        role.Revoke("Employee.View");

        Assert.Empty(role.Permissions);
    }
}
