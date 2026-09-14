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
}
