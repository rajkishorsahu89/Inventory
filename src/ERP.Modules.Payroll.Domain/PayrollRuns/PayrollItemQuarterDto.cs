namespace ERP.Modules.Payroll.Domain.PayrollRuns;

// One employee's Completed PayrollItem figures for one pay period within a
// financial-year quarter — spans all employees (unlike PayrollItemPeriodDto, which
// is scoped to one), needed by Form 24Q's deductee-wise quarterly return.
public record PayrollItemQuarterDto(
    Guid EmployeeId,
    int PayPeriodMonth,
    int PayPeriodYear,
    decimal GrossPay,
    decimal TaxDeducted);
