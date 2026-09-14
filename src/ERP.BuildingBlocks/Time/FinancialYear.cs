namespace ERP.BuildingBlocks.Time;

// Indian financial year: 1 April to 31 March. Stored/passed as an int "start year" —
// FY 2025-26 is StartYear 2025 — so it sorts and range-compares correctly in SQL
// without the lexicographic footguns of a "2025-26" string. Every function here takes
// its "as of" date explicitly rather than reaching for DateTime.Now/UtcNow, matching
// the rest of the codebase's convention of always passing period info in explicitly
// (e.g. PayrollRun.PayPeriodMonth/PayPeriodYear).
public static class FinancialYear
{
    public static int StartYearFor(int calendarMonth, int calendarYear)
    {
        if (calendarMonth is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(calendarMonth), "Month must be between 1 and 12.");

        // Jan-Mar belong to the FY that started the previous calendar year.
        return calendarMonth >= 4 ? calendarYear : calendarYear - 1;
    }

    public static int StartYearFor(DateOnly asOf) => StartYearFor(asOf.Month, asOf.Year);

    public static (DateOnly Start, DateOnly End) RangeFor(int startYear)
        => (new DateOnly(startYear, 4, 1), new DateOnly(startYear + 1, 3, 31));

    public static int Current(DateOnly asOf) => StartYearFor(asOf);

    // Number of months from (calendarMonth, calendarYear) to the end of its FY,
    // inclusive of the given month — e.g. April = 12, March = 1. Used to project
    // remaining-year income for annualized TDS.
    public static int MonthsRemainingInFinancialYear(int calendarMonth, int calendarYear)
    {
        var startYear = StartYearFor(calendarMonth, calendarYear);
        var (_, end) = RangeFor(startYear);
        var monthsFromStart = calendarMonth >= 4 ? calendarMonth - 4 : calendarMonth + 8;
        return 12 - monthsFromStart;
    }

    public static string ToDisplayString(int startYear) => $"{startYear}-{(startYear + 1) % 100:D2}";

    // Indian FY quarters: Q1 Apr-Jun, Q2 Jul-Sep, Q3 Oct-Dec, Q4 Jan-Mar — the
    // statutory grouping Form 24Q files by and Form 16 Part A summarizes by.
    public static int QuarterFor(int calendarMonth)
    {
        if (calendarMonth is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(calendarMonth), "Month must be between 1 and 12.");

        return calendarMonth switch
        {
            >= 4 and <= 6 => 1,
            >= 7 and <= 9 => 2,
            >= 10 and <= 12 => 3,
            _ => 4 // Jan-Mar
        };
    }
}
