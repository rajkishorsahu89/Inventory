using ERP.Modules.HR.Domain.Leave;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class LeaveDayCalculatorTests
{
    [Fact]
    public void CountChargeableDays_SingleWeekday_ReturnsOne()
    {
        // 2026-01-12 is a Monday.
        var days = LeaveDayCalculator.CountChargeableDays(
            new DateOnly(2026, 1, 12), new DateOnly(2026, 1, 12), new HashSet<DateOnly>());

        Assert.Equal(1, days);
    }

    [Fact]
    public void CountChargeableDays_SpanningWeekend_ExcludesSaturdayAndSunday()
    {
        // Monday 2026-01-12 through Sunday 2026-01-18 — 5 weekdays, 2 weekend days.
        var days = LeaveDayCalculator.CountChargeableDays(
            new DateOnly(2026, 1, 12), new DateOnly(2026, 1, 18), new HashSet<DateOnly>());

        Assert.Equal(5, days);
    }

    [Fact]
    public void CountChargeableDays_WithHolidayInRange_ExcludesHoliday()
    {
        // Mon 2026-01-12 through Fri 2026-01-16 is 5 weekdays; excluding the
        // Wednesday holiday leaves 4.
        var holiday = new DateOnly(2026, 1, 14);
        var holidays = new HashSet<DateOnly> { holiday };

        var days = LeaveDayCalculator.CountChargeableDays(new DateOnly(2026, 1, 12), new DateOnly(2026, 1, 16), holidays);

        Assert.Equal(4, days);
    }

    [Fact]
    public void CountChargeableDays_EntireRangeIsWeekend_ReturnsZero()
    {
        // 2026-01-17 (Sat) to 2026-01-18 (Sun).
        var days = LeaveDayCalculator.CountChargeableDays(
            new DateOnly(2026, 1, 17), new DateOnly(2026, 1, 18), new HashSet<DateOnly>());

        Assert.Equal(0, days);
    }
}
