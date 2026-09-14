using ERP.BuildingBlocks.Time;

namespace ERP.Platform.Tests;

public class FinancialYearTests
{
    [Theory]
    [InlineData(4, 1)]
    [InlineData(5, 1)]
    [InlineData(6, 1)]
    [InlineData(7, 2)]
    [InlineData(8, 2)]
    [InlineData(9, 2)]
    [InlineData(10, 3)]
    [InlineData(11, 3)]
    [InlineData(12, 3)]
    [InlineData(1, 4)]
    [InlineData(2, 4)]
    [InlineData(3, 4)]
    public void QuarterFor_MapsCalendarMonthToCorrectFinancialQuarter(int calendarMonth, int expectedQuarter)
        => Assert.Equal(expectedQuarter, FinancialYear.QuarterFor(calendarMonth));

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void QuarterFor_WithInvalidMonth_ThrowsArgumentOutOfRangeException(int calendarMonth)
        => Assert.Throws<ArgumentOutOfRangeException>(() => FinancialYear.QuarterFor(calendarMonth));
}
