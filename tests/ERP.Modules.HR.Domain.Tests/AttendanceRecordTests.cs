using System.Linq;
using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Attendance;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class AttendanceRecordTests
{
    [Fact]
    public void CheckIn_SetsCheckInAtAndSource()
    {
        var record = AttendanceRecord.CheckIn(Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow), AttendanceSource.Web);

        Assert.Null(record.CheckOutAt);
        Assert.Equal(AttendanceSource.Web, record.Source);
        Assert.Single(record.Sessions);
    }

    [Fact]
    public void CheckOut_WhenNotYetCheckedOut_SetsCheckOutAt()
    {
        var record = AttendanceRecord.CheckIn(Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow), AttendanceSource.Web);

        record.CheckOut();

        Assert.NotNull(record.CheckOutAt);
    }

    [Fact]
    public void CheckOut_WhenAlreadyCheckedOut_ThrowsDomainException()
    {
        var record = AttendanceRecord.CheckIn(Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow), AttendanceSource.Web);
        record.CheckOut();

        Assert.Throws<DomainException>(() => record.CheckOut());
    }

    [Fact]
    public void Resume_WhenCheckedOut_OpensANewSession()
    {
        var record = AttendanceRecord.CheckIn(Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow), AttendanceSource.Web);
        var originalCheckInAt = record.CheckInAt;
        record.CheckOut();

        record.Resume();

        Assert.Equal(2, record.Sessions.Count);
        Assert.Null(record.CheckOutAt);
        Assert.Equal(originalCheckInAt, record.CheckInAt);
    }

    [Fact]
    public void Resume_WhenAlreadyCheckedIn_ThrowsDomainException()
    {
        var record = AttendanceRecord.CheckIn(Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow), AttendanceSource.Web);

        Assert.Throws<DomainException>(() => record.Resume());
    }

    [Fact]
    public void Resume_ThenCheckOut_ClosesTheSecondSession()
    {
        var record = AttendanceRecord.CheckIn(Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow), AttendanceSource.Web);
        record.CheckOut();
        record.Resume();

        record.CheckOut();

        Assert.Equal(2, record.Sessions.Count);
        Assert.All(record.Sessions, s => Assert.NotNull(s.CheckOutAt));
        Assert.NotNull(record.CheckOutAt);
    }

    [Fact]
    public void CreateManual_WithCheckOutBeforeCheckIn_ThrowsDomainException()
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow);
        var checkInAt = new DateTime(date.Year, date.Month, date.Day, 10, 0, 0, DateTimeKind.Utc);
        var checkOutAt = checkInAt.AddHours(-1);

        Assert.Throws<DomainException>(() =>
            AttendanceRecord.CreateManual(Guid.NewGuid(), Guid.NewGuid(), date, checkInAt, checkOutAt, AttendanceSource.Web));
    }

    [Fact]
    public void CreateManual_WithValidTimes_SetsBothTimes()
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow);
        var checkInAt = new DateTime(date.Year, date.Month, date.Day, 9, 0, 0, DateTimeKind.Utc);
        var checkOutAt = checkInAt.AddHours(8);

        var record = AttendanceRecord.CreateManual(Guid.NewGuid(), Guid.NewGuid(), date, checkInAt, checkOutAt, AttendanceSource.Web);

        Assert.Equal(checkInAt, record.CheckInAt);
        Assert.Equal(checkOutAt, record.CheckOutAt);
    }

    [Fact]
    public void Regularize_WithCheckOutBeforeCheckIn_ThrowsDomainException()
    {
        var record = AttendanceRecord.CheckIn(Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow), AttendanceSource.Web);
        var newCheckInAt = DateTime.UtcNow;

        Assert.Throws<DomainException>(() => record.Regularize(newCheckInAt, newCheckInAt.AddHours(-1)));
    }

    [Fact]
    public void Regularize_WithValidTimes_UpdatesTimes()
    {
        var record = AttendanceRecord.CheckIn(Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow), AttendanceSource.Web);
        var newCheckInAt = DateTime.UtcNow.AddHours(-9);
        var newCheckOutAt = DateTime.UtcNow;

        record.Regularize(newCheckInAt, newCheckOutAt);

        Assert.Equal(newCheckInAt, record.CheckInAt);
        Assert.Equal(newCheckOutAt, record.CheckOutAt);
    }

    [Fact]
    public void Regularize_ReplacesSessionsWithOneMatchingSession()
    {
        var record = AttendanceRecord.CheckIn(Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow), AttendanceSource.Web);
        var newCheckInAt = DateTime.UtcNow.AddHours(-9);
        var newCheckOutAt = DateTime.UtcNow;

        record.Regularize(newCheckInAt, newCheckOutAt);

        var session = Assert.Single(record.Sessions);
        Assert.Equal(newCheckInAt, session.CheckInAt);
        Assert.Equal(newCheckOutAt, session.CheckOutAt);
    }

    private static DateTime At(int hour) => new(2026, 9, 17, hour, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void FoldBiometricPunch_FirstPunchOfTheDay_OpensASession()
    {
        var record = AttendanceRecord.CreateManual(
            Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(At(9)), At(9), null, AttendanceSource.Biometric);

        var session = Assert.Single(record.Sessions);
        Assert.Equal(At(9), session.CheckInAt);
        Assert.Null(session.CheckOutAt);
        Assert.Equal(At(9), record.CheckInAt);
        Assert.Null(record.CheckOutAt);
    }

    [Fact]
    public void FoldBiometricPunch_SecondPunch_ClosesTheOpenSession()
    {
        var record = AttendanceRecord.CreateManual(
            Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(At(9)), At(9), null, AttendanceSource.Biometric);

        record.FoldBiometricPunch(At(13));

        var session = Assert.Single(record.Sessions);
        Assert.Equal(At(9), session.CheckInAt);
        Assert.Equal(At(13), session.CheckOutAt);
        Assert.Equal(At(13), record.CheckOutAt);
    }

    // The actual lunch-break case: 9am in, 1pm out (lunch), 2pm in, 6pm out should
    // produce two sessions, not one [9am, 6pm] span that erases the break.
    [Fact]
    public void FoldBiometricPunch_LunchBreakSequence_ProducesTwoSessions()
    {
        var record = AttendanceRecord.CreateManual(
            Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(At(9)), At(9), null, AttendanceSource.Biometric);

        record.FoldBiometricPunch(At(13));

        // Still on lunch — CheckOutAt should read as the (closed) first session's
        // check-out, not as "still in" and not as the eventual end of the day.
        Assert.Equal(At(13), record.CheckOutAt);

        record.FoldBiometricPunch(At(14));

        // Back from lunch — a new open session means CheckOutAt goes back to null.
        Assert.Null(record.CheckOutAt);

        record.FoldBiometricPunch(At(18));

        Assert.Equal(2, record.Sessions.Count);
        var sessions = record.Sessions.OrderBy(s => s.CheckInAt).ToList();
        Assert.Equal((At(9), (DateTime?)At(13)), (sessions[0].CheckInAt, sessions[0].CheckOutAt));
        Assert.Equal((At(14), (DateTime?)At(18)), (sessions[1].CheckInAt, sessions[1].CheckOutAt));
        Assert.Equal(At(9), record.CheckInAt);
        Assert.Equal(At(18), record.CheckOutAt);
    }

    [Fact]
    public void FoldBiometricPunch_OutOfOrderOrDuplicatePunch_IsANoOp()
    {
        var record = AttendanceRecord.CreateManual(
            Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(At(9)), At(9), null, AttendanceSource.Biometric);
        record.FoldBiometricPunch(At(13));

        record.FoldBiometricPunch(At(11)); // earlier than the last recorded timestamp
        record.FoldBiometricPunch(At(13)); // exact duplicate

        var session = Assert.Single(record.Sessions);
        Assert.Equal(At(9), session.CheckInAt);
        Assert.Equal(At(13), session.CheckOutAt);
    }
}
