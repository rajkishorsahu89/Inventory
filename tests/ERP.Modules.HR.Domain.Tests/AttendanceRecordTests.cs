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
}
