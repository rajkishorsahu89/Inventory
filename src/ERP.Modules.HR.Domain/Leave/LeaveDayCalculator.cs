namespace ERP.Modules.HR.Domain.Leave;

// Excludes non-working days and holidays from a leave span so day-counting reflects
// actual working days charged against a balance. When workingDays is provided it
// drives the exclusion; without it the calculator falls back to Mon–Fri.
// No I/O of its own — callers supply both sets from wherever they're stored,
// which keeps this trivially unit-testable.
public static class LeaveDayCalculator
{
    public static int CountChargeableDays(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlySet<DateOnly> holidays,
        IReadOnlySet<DayOfWeek>? workingDays = null)
    {
        var count = 0;
        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            var isWorkingDay = workingDays is not null
                ? workingDays.Contains(date.DayOfWeek)
                : date.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday;

            if (!isWorkingDay) continue;
            if (holidays.Contains(date)) continue;

            count++;
        }

        return count;
    }
}
