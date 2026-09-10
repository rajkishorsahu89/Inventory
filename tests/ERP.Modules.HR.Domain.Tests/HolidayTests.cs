using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Holidays;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class HolidayTests
{
    [Fact]
    public void Create_WithValidData_SetsFields()
    {
        var holiday = Holiday.Create(Guid.NewGuid(), new DateOnly(2026, 1, 26), "Republic Day");

        Assert.Equal(new DateOnly(2026, 1, 26), holiday.Date);
        Assert.Equal("Republic Day", holiday.Name);
    }

    [Fact]
    public void Create_WithEmptyName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Holiday.Create(Guid.NewGuid(), new DateOnly(2026, 1, 26), ""));

    [Fact]
    public void Update_WithValidData_UpdatesFields()
    {
        var holiday = Holiday.Create(Guid.NewGuid(), new DateOnly(2026, 1, 26), "Republic Day");

        holiday.Update(new DateOnly(2026, 8, 15), "Independence Day");

        Assert.Equal(new DateOnly(2026, 8, 15), holiday.Date);
        Assert.Equal("Independence Day", holiday.Name);
    }

    [Fact]
    public void Update_WithEmptyName_ThrowsDomainException()
    {
        var holiday = Holiday.Create(Guid.NewGuid(), new DateOnly(2026, 1, 26), "Republic Day");

        Assert.Throws<DomainException>(() => holiday.Update(new DateOnly(2026, 8, 15), ""));
    }
}
