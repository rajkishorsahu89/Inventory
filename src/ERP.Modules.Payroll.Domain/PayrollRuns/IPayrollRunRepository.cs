namespace ERP.Modules.Payroll.Domain.PayrollRuns;

public interface IPayrollRunRepository
{
    Task<PayrollRun?> GetById(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsForPeriod(int payPeriodMonth, int payPeriodYear, CancellationToken cancellationToken);
    Task<bool> IsLockedForPeriod(int payPeriodMonth, int payPeriodYear, CancellationToken cancellationToken);
    Task<PayrollRun?> GetCompletedForPeriod(int payPeriodMonth, int payPeriodYear, CancellationToken cancellationToken);
    Task Add(PayrollRun payrollRun, CancellationToken cancellationToken);

    // Batched once per run (same style as ILoanRepository.GetActiveByEmployeeIds
    // etc.), not once per employee. PayrollItem has no TenantId of its own (it's a
    // child of PayrollRun, reachable only through it), so this must join through
    // PayrollRuns to apply tenant scoping — implementations must not query
    // PayrollItems directly without that join. Scoped to Completed runs only, so a
    // reversed or discarded run's items are automatically excluded with no extra
    // bookkeeping.
    Task<IReadOnlyList<PayrollItemFinancialYearTotals>> GetCompletedItemTotalsByEmployeeIds(
        IReadOnlyList<Guid> employeeIds, int financialYearStartYear, CancellationToken cancellationToken);

    // One employee's raw per-month figures for the FY, not pre-summed — Form 16
    // needs quarter-wise TDS (derived by the caller from PayPeriodMonth) and the
    // full annual breakup, neither producible from a single aggregate.
    Task<IReadOnlyList<PayrollItemPeriodDto>> GetCompletedItemsForFinancialYear(
        Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken);

    // All employees' Completed PayrollItems for one FY quarter — Form 24Q's
    // deductee-wise return, quarter derived from the caller (1=Apr-Jun ...
    // 4=Jan-Mar, see FinancialYear.QuarterFor).
    Task<IReadOnlyList<PayrollItemQuarterDto>> GetCompletedItemsForQuarter(
        int financialYearStartYear, int quarter, CancellationToken cancellationToken);

    // All employees' Completed PayrollItem PF figures for one wage month — PF ECR's
    // monthly return. One row per contributing run; the caller sums by EmployeeId to
    // cover the (rare) case of a Regular and an OffCycle run both completing in the
    // same wage month.
    Task<IReadOnlyList<PayrollItemPfMonthDto>> GetCompletedItemsForPeriod(
        int payPeriodMonth, int payPeriodYear, CancellationToken cancellationToken);

    // All employees' Completed PayrollItem ESI figures for one ESI half-yearly
    // contribution period (1=Apr-Sep, 2=Oct-Mar — ESI's own period, distinct from
    // 24Q's quarters). One row per month; the caller sums by EmployeeId across the
    // half for the ESI Return.
    Task<IReadOnlyList<PayrollItemHalfDto>> GetCompletedItemsForContributionPeriod(
        int financialYearStartYear, int half, CancellationToken cancellationToken);

    // One employee's Completed items whose pay period is on or after the given
    // month/year — used for retroactive arrears calculation.
    Task<IReadOnlyList<PayrollItemPeriodDto>> GetCompletedItemsForEmployeeSince(
        Guid employeeId, int fromMonth, int fromYear, CancellationToken cancellationToken);
}
