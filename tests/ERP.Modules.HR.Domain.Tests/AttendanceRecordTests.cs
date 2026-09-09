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
}
