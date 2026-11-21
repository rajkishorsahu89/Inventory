using ERP.Modules.Payroll.Domain.PayrollRuns;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Repositories;

public class PayrollRunRepository : IPayrollRunRepository
{
    private readonly PayrollDbContext _db;

    public PayrollRunRepository(PayrollDbContext db)
    {
        _db = db;
    }

    public Task<PayrollRun?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.PayrollRuns.Include(r => r.Items).SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<bool> ExistsForPeriod(int payPeriodMonth, int payPeriodYear, CancellationToken cancellationToken)
        => _db.PayrollRuns.AnyAsync(
            r => r.PayPeriodMonth == payPeriodMonth && r.PayPeriodYear == payPeriodYear
                && r.Status != PayrollRunStatus.Reversed && r.Status != PayrollRunStatus.Discarded,
            cancellationToken);

    public Task<bool> IsLockedForPeriod(int payPeriodMonth, int payPeriodYear, CancellationToken cancellationToken)
        => _db.PayrollRuns.AnyAsync(
            r => r.PayPeriodMonth == payPeriodMonth && r.PayPeriodYear == payPeriodYear
                && r.Status == PayrollRunStatus.Completed && r.IsLocked,
            cancellationToken);

    public Task<PayrollRun?> GetCompletedForPeriod(int payPeriodMonth, int payPeriodYear, CancellationToken cancellationToken)
        => _db.PayrollRuns
            .Include(r => r.Items)
            .FirstOrDefaultAsync(
                r => r.PayPeriodMonth == payPeriodMonth && r.PayPeriodYear == payPeriodYear
                    && r.Status == PayrollRunStatus.Completed,
                cancellationToken);

    public Task Add(PayrollRun payrollRun, CancellationToken cancellationToken)
    {
        _db.PayrollRuns.Add(payrollRun);
        return Task.CompletedTask;
    }

    // _db.PayrollRuns already carries the tenant HasQueryFilter, so joining PayrollItem
    // (which has no TenantId of its own) through it is what makes this tenant-safe —
    // querying _db.Set<PayrollItem>() on its own would not be.
    public async Task<IReadOnlyList<PayrollItemFinancialYearTotals>> GetCompletedItemTotalsByEmployeeIds(
        IReadOnlyList<Guid> employeeIds, int financialYearStartYear, CancellationToken cancellationToken)
    {
        // Indian FY: April (start year) through March (start year + 1).
        var nextYear = financialYearStartYear + 1;

        var items =
            from run in _db.PayrollRuns
            join item in _db.Set<PayrollItem>() on run.Id equals item.PayrollRunId
            where run.Status == PayrollRunStatus.Completed
                && employeeIds.Contains(item.EmployeeId)
                && ((run.PayPeriodYear == financialYearStartYear && run.PayPeriodMonth >= 4)
                    || (run.PayPeriodYear == nextYear && run.PayPeriodMonth <= 3))
            select item;

        return await items
            .GroupBy(i => i.EmployeeId)
            .Select(g => new PayrollItemFinancialYearTotals(
                g.Key,
                g.Sum(i => i.GrossPay),
                g.Sum(i => i.BonusAmount),
                g.Sum(i => i.PfEmployeeContribution),
                g.Sum(i => i.TaxDeducted)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PayrollItemPeriodDto>> GetCompletedItemsForFinancialYear(
        Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
    {
        var nextYear = financialYearStartYear + 1;

        var items =
            from run in _db.PayrollRuns
            join item in _db.Set<PayrollItem>() on run.Id equals item.PayrollRunId
            where run.Status == PayrollRunStatus.Completed
                && item.EmployeeId == employeeId
                && ((run.PayPeriodYear == financialYearStartYear && run.PayPeriodMonth >= 4)
                    || (run.PayPeriodYear == nextYear && run.PayPeriodMonth <= 3))
            orderby run.PayPeriodYear, run.PayPeriodMonth
            select new PayrollItemPeriodDto(
                run.PayPeriodMonth, run.PayPeriodYear, item.Basic, item.Hra, item.SpecialAllowance, item.GrossPay,
                item.BonusAmount, item.PfEmployeeContribution, item.EsiEmployeeDeduction, item.TaxDeducted);

        return await items.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PayrollItemQuarterDto>> GetCompletedItemsForQuarter(
        int financialYearStartYear, int quarter, CancellationToken cancellationToken)
    {
        // Indian FY quarters: Q1 Apr-Jun, Q2 Jul-Sep, Q3 Oct-Dec (all in the FY's
        // start calendar year), Q4 Jan-Mar (in the FY's end calendar year).
        var (startMonth, endMonth, calendarYear) = quarter switch
        {
            1 => (4, 6, financialYearStartYear),
            2 => (7, 9, financialYearStartYear),
            3 => (10, 12, financialYearStartYear),
            4 => (1, 3, financialYearStartYear + 1),
            _ => throw new ArgumentOutOfRangeException(nameof(quarter), "Quarter must be between 1 and 4.")
        };

        var items =
            from run in _db.PayrollRuns
            join item in _db.Set<PayrollItem>() on run.Id equals item.PayrollRunId
            where run.Status == PayrollRunStatus.Completed
                && run.PayPeriodYear == calendarYear && run.PayPeriodMonth >= startMonth && run.PayPeriodMonth <= endMonth
            select new PayrollItemQuarterDto(item.EmployeeId, run.PayPeriodMonth, run.PayPeriodYear, item.GrossPay, item.TaxDeducted);

        return await items.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PayrollItemPfMonthDto>> GetCompletedItemsForPeriod(
        int payPeriodMonth, int payPeriodYear, CancellationToken cancellationToken)
    {
        var items =
            from run in _db.PayrollRuns
            join item in _db.Set<PayrollItem>() on run.Id equals item.PayrollRunId
            where run.Status == PayrollRunStatus.Completed
                && run.PayPeriodMonth == payPeriodMonth && run.PayPeriodYear == payPeriodYear
            select new PayrollItemPfMonthDto(
                item.EmployeeId, item.GrossPay, item.PfWage, item.PfEmployeeContribution,
                item.PfEmployerContribution, item.PensionContribution, item.EdliContribution);

        return await items.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PayrollItemPeriodDto>> GetCompletedItemsForEmployeeSince(
        Guid employeeId, int fromMonth, int fromYear, CancellationToken cancellationToken)
    {
        var items =
            from run in _db.PayrollRuns
            join item in _db.Set<PayrollItem>() on run.Id equals item.PayrollRunId
            where run.Status == PayrollRunStatus.Completed
                && item.EmployeeId == employeeId
                && (run.PayPeriodYear > fromYear
                    || (run.PayPeriodYear == fromYear && run.PayPeriodMonth >= fromMonth))
            orderby run.PayPeriodYear, run.PayPeriodMonth
            select new PayrollItemPeriodDto(
                run.PayPeriodMonth, run.PayPeriodYear, item.Basic, item.Hra, item.SpecialAllowance, item.GrossPay,
                item.BonusAmount, item.PfEmployeeContribution, item.EsiEmployeeDeduction, item.TaxDeducted);

        return await items.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PayrollItemHalfDto>> GetCompletedItemsForContributionPeriod(
        int financialYearStartYear, int half, CancellationToken cancellationToken)
    {
        // ESI contribution periods: 1 = Apr-Sep (both in the FY's start calendar
        // year), 2 = Oct-Mar (Oct-Dec in the start year, Jan-Mar in the next).
        var items = half switch
        {
            1 =>
                from run in _db.PayrollRuns
                join item in _db.Set<PayrollItem>() on run.Id equals item.PayrollRunId
                where run.Status == PayrollRunStatus.Completed
                    && run.PayPeriodYear == financialYearStartYear && run.PayPeriodMonth >= 4 && run.PayPeriodMonth <= 9
                select new PayrollItemHalfDto(
                    item.EmployeeId, run.PayPeriodMonth, run.PayPeriodYear, item.GrossPay,
                    item.EsiEmployeeDeduction, item.EsiEmployerContribution),
            2 =>
                from run in _db.PayrollRuns
                join item in _db.Set<PayrollItem>() on run.Id equals item.PayrollRunId
                where run.Status == PayrollRunStatus.Completed
                    && ((run.PayPeriodYear == financialYearStartYear && run.PayPeriodMonth >= 10)
                        || (run.PayPeriodYear == financialYearStartYear + 1 && run.PayPeriodMonth <= 3))
                select new PayrollItemHalfDto(
                    item.EmployeeId, run.PayPeriodMonth, run.PayPeriodYear, item.GrossPay,
                    item.EsiEmployeeDeduction, item.EsiEmployerContribution),
            _ => throw new ArgumentOutOfRangeException(nameof(half), "Half must be 1 or 2.")
        };

        return await items.ToListAsync(cancellationToken);
    }
}
