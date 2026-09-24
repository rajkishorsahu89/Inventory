using ERP.Platform.Users;
using Xunit;

namespace ERP.Platform.Tests;

public class UserActivationTests
{
    [Fact]
    public void Create_IsActiveByDefault()
    {
        var user = User.Create(Guid.NewGuid(), Guid.NewGuid(), "asha.rao@example.com", "Asha", "Rao", "hash");

        Assert.True(user.IsActive);
    }

    [Fact]
    public void Deactivate_SetsIsActiveFalse()
    {
        var user = User.Create(Guid.NewGuid(), Guid.NewGuid(), "asha.rao@example.com", "Asha", "Rao", "hash");

        user.Deactivate();

        Assert.False(user.IsActive);
    }

    [Fact]
    public void Reactivate_SetsIsActiveTrue()
    {
        var user = User.Create(Guid.NewGuid(), Guid.NewGuid(), "asha.rao@example.com", "Asha", "Rao", "hash");
        user.Deactivate();

        user.Reactivate();

        Assert.True(user.IsActive);
    }
}
