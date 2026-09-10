namespace ERP.Modules.HR.Domain.Leave;

// Excludes weekends and holidays from a leave span so day-counting reflects actual
// working days charged against a balance, not just a raw calendar-date span. No I/O
// of its own — callers (Application layer) supply holiday dates from wherever
// they're stored, which keeps this trivially unit-testable.
public static class LeaveDayCalculator
{
    public static int CountChargeableDays(DateOnly startDate, DateOnly endDate, IReadOnlySet<DateOnly> holidays)
    {
        var count = 0;
        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;
            if (holidays.Contains(date))
                continue;

            count++;
        }

        return count;
    }
}
