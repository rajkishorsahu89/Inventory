using ERP.Modules.HR.Domain.BiometricDevices;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class BiometricPunchFoldTests
{
    private static DateTime At(int hour, int minute = 0) => new(2026, 9, 15, hour, minute, 0, DateTimeKind.Utc);

    [Fact]
    public void SecondPunch_LaterThanFirst_BecomesCheckOut()
    {
        // First punch already recorded as check-in only (CheckOutAt still null).
        var (checkInAt, checkOutAt) = BiometricPunchFold.Apply(At(9), null, At(18));

        Assert.Equal(At(9), checkInAt);
        Assert.Equal(At(18), checkOutAt);
    }

    [Fact]
    public void ThirdPunch_ArrivingOutOfOrder_DoesNotRegressCheckOut()
    {
        // State after punches at 09:00 and 18:00; a 13:00 punch arrives last.
        var (checkInAt, checkOutAt) = BiometricPunchFold.Apply(At(9), At(18), At(13));

        Assert.Equal(At(9), checkInAt);
        Assert.Equal(At(18), checkOutAt);
    }

    [Fact]
    public void EarlierPunch_ArrivingAfterCheckOutIsSet_MovesCheckInBackAndKeepsCheckOut()
    {
        var (checkInAt, checkOutAt) = BiometricPunchFold.Apply(At(9), At(18), At(8, 45));

        Assert.Equal(At(8, 45), checkInAt);
        Assert.Equal(At(18), checkOutAt);
    }

    [Fact]
    public void LaterPunchArrivingBeforeEarlierPunch_StillEndsWithCorrectCheckInAndCheckOut()
    {
        // The 18:00 punch is processed first (becomes the sole recorded value),
        // then the 09:00 punch arrives — this must NOT lose the 18:00 value.
        var afterFirstPunch = (CheckInAt: At(18), CheckOutAt: (DateTime?)null);

        var (checkInAt, checkOutAt) = BiometricPunchFold.Apply(afterFirstPunch.CheckInAt, afterFirstPunch.CheckOutAt, At(9));

        Assert.Equal(At(9), checkInAt);
        Assert.Equal(At(18), checkOutAt);
    }

    [Fact]
    public void ExactDuplicatePunch_LeavesCheckOutNull()
    {
        var (checkInAt, checkOutAt) = BiometricPunchFold.Apply(At(9), null, At(9));

        Assert.Equal(At(9), checkInAt);
        Assert.Null(checkOutAt);
    }

    [Fact]
    public void PunchBetweenExistingCheckInAndCheckOut_LeavesBothUnchanged()
    {
        var (checkInAt, checkOutAt) = BiometricPunchFold.Apply(At(9), At(18), At(13));

        Assert.Equal(At(9), checkInAt);
        Assert.Equal(At(18), checkOutAt);
    }
}
