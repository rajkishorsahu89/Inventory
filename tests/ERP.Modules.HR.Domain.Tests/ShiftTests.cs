using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Shifts;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class ShiftTests
{
    private static Shift CreateShift()
        => Shift.Create(Guid.NewGuid(), "General Shift", new TimeOnly(9, 0), new TimeOnly(18, 0), 15);

    [Fact]
    public void Create_WithValidData_SetsFields()
    {
        var shift = CreateShift();

        Assert.Equal("General Shift", shift.Name);
        Assert.Equal(new TimeOnly(9, 0), shift.StartTime);
        Assert.Equal(new TimeOnly(18, 0), shift.EndTime);
        Assert.Equal(15, shift.GraceMinutes);
    }

    [Fact]
    public void Create_WithEmptyName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Shift.Create(Guid.NewGuid(), "", new TimeOnly(9, 0), new TimeOnly(18, 0), 0));

    [Fact]
    public void Create_WithNegativeGraceMinutes_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Shift.Create(Guid.NewGuid(), "Night Shift", new TimeOnly(22, 0), new TimeOnly(7, 0), -5));

    [Fact]
    public void Update_WithValidData_UpdatesFields()
    {
        var shift = CreateShift();

        shift.Update("Night Shift", new TimeOnly(22, 0), new TimeOnly(7, 0), 10);

        Assert.Equal("Night Shift", shift.Name);
        Assert.Equal(new TimeOnly(22, 0), shift.StartTime);
        Assert.Equal(new TimeOnly(7, 0), shift.EndTime);
        Assert.Equal(10, shift.GraceMinutes);
    }
}
