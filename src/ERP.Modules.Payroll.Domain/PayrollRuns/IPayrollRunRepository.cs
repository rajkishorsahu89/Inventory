namespace ERP.Modules.Payroll.Domain.PayrollRuns;

public interface IPayrollRunRepository
{
    Task<PayrollRun?> GetById(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsForPeriod(int payPeriodMonth, int payPeriodYear, CancellationToken cancellationToken);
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
}
