namespace ERP.Modules.Payroll.Domain.PayrollRuns;

// One employee's Completed PayrollItem PF/EDLI figures for one wage month — spans
// all employees (like PayrollItemQuarterDto), needed by the PF ECR monthly return.
// One row per contributing run, not pre-aggregated — a Regular and an OffCycle run
// can both complete in the same wage month (PayrollRun.PayPeriodMonth/Year), and PF
// ECR reports one line per employee per month, so the caller must sum these.
public record PayrollItemPfMonthDto(
    Guid EmployeeId,
    decimal GrossPay,
    decimal PfWage,
    decimal PfEmployeeContribution,
    decimal PfEmployerContribution,
    decimal PensionContribution,
    decimal EdliContribution);
