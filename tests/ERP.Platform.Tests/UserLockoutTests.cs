using ERP.Platform.Staff;
using ERP.Platform.Users;
using Xunit;

namespace ERP.Platform.Tests;

public class UserLockoutTests
{
    [Fact]
    public void RecordFailedLogin_BelowThreshold_DoesNotLockOut()
    {
        var user = User.Create(Guid.NewGuid(), Guid.NewGuid(), "asha.rao@example.com", "Asha", "Rao", "hash");

        for (var i = 0; i < 4; i++)
            user.RecordFailedLogin();

        Assert.False(user.IsLockedOut());
    }

    [Fact]
    public void RecordFailedLogin_AtThreshold_LocksOut()
    {
        var user = User.Create(Guid.NewGuid(), Guid.NewGuid(), "asha.rao@example.com", "Asha", "Rao", "hash");

        for (var i = 0; i < 5; i++)
            user.RecordFailedLogin();

        Assert.True(user.IsLockedOut());
    }

    [Fact]
    public void RecordSuccessfulLogin_ResetsFailedAttemptsAndLockout()
    {
        var user = User.Create(Guid.NewGuid(), Guid.NewGuid(), "asha.rao@example.com", "Asha", "Rao", "hash");
        for (var i = 0; i < 5; i++)
            user.RecordFailedLogin();
        Assert.True(user.IsLockedOut());

        user.RecordSuccessfulLogin();

        Assert.False(user.IsLockedOut());
        Assert.Equal(0, user.FailedLoginAttempts);
    }

    [Fact]
    public void StaffUser_RecordFailedLogin_AtThreshold_LocksOut()
    {
        var staff = PlatformStaffUser.Create(Guid.NewGuid(), "staff@platform.local", "Staff", "One", "hash", StaffRole.Support);

        for (var i = 0; i < 5; i++)
            staff.RecordFailedLogin();

        Assert.True(staff.IsLockedOut());
    }

    [Fact]
    public void StaffUser_RecordSuccessfulLogin_ResetsLockout()
    {
        var staff = PlatformStaffUser.Create(Guid.NewGuid(), "staff@platform.local", "Staff", "One", "hash", StaffRole.Support);
        for (var i = 0; i < 5; i++)
            staff.RecordFailedLogin();

        staff.RecordSuccessfulLogin();

        Assert.False(staff.IsLockedOut());
        Assert.Equal(0, staff.FailedLoginAttempts);
    }
}
