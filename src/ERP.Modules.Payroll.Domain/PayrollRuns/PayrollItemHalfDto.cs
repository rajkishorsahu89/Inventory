namespace ERP.Modules.Payroll.Domain.PayrollRuns;

// One employee's Completed PayrollItem ESI figures for one pay period within an
// ESI half-yearly contribution period — spans all employees (like
// PayrollItemQuarterDto), needed by the half-yearly ESI Return. One row per month,
// not pre-aggregated — the caller sums across the half by EmployeeId, same pattern
// Form24QFileBuilder already uses for its own quarter-wide GroupBy.
public record PayrollItemHalfDto(
    Guid EmployeeId,
    int PayPeriodMonth,
    int PayPeriodYear,
    decimal GrossPay,
    decimal EsiEmployeeDeduction,
    decimal EsiEmployerContribution);
