using ERP.Modules.Payroll.Application.Payslips;
using ERP.Modules.Payroll.Domain.PayrollRuns;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence;

public class PayslipReadService : IPayslipReadService
{
    private readonly PayrollDbContext _db;

    public PayslipReadService(PayrollDbContext db)
    {
        _db = db;
    }

    // PayrollItem has no DbSet of its own (it's a child of PayrollRun, reachable
    // only via PayrollRun.Items elsewhere) but Set<T>() still queries it directly —
    // needed here since payslips are naturally "by employee", not "by run".
    // Draft runs are excluded — their figures haven't been approved yet, so an
    // employee shouldn't see them as if they were a real payslip. Reversed runs
    // stay visible (with RunStatus flowing through) since they're still part of
    // the employee's pay history, just superseded.
    public async Task<IReadOnlyList<PayslipSummaryDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await (
            from item in _db.Set<PayrollItem>().AsNoTracking().Where(i => i.EmployeeId == employeeId)
            join run in _db.PayrollRuns.AsNoTracking() on item.PayrollRunId equals run.Id
            where run.Status != PayrollRunStatus.Draft
            orderby run.RunDate descending
            select new PayslipSummaryDto(run.Id, run.PayPeriodMonth, run.PayPeriodYear, run.Status.ToString(), run.RunDate, item.NetPay))
            .ToListAsync(cancellationToken);

    public async Task<PayslipDto?> GetForEmployeeAndRun(Guid employeeId, Guid payrollRunId, CancellationToken cancellationToken)
        => await (
            from item in _db.Set<PayrollItem>().AsNoTracking()
                .Where(i => i.EmployeeId == employeeId && i.PayrollRunId == payrollRunId)
            join run in _db.PayrollRuns.AsNoTracking() on item.PayrollRunId equals run.Id
            where run.Status != PayrollRunStatus.Draft
            select new PayslipDto(
                run.Id, run.PayPeriodMonth, run.PayPeriodYear, run.Status.ToString(), run.RunDate,
                item.Basic, item.Hra, item.SpecialAllowance, item.GrossPay,
                item.PfEmployeeContribution, item.PfEmployerContribution, item.PensionContribution,
                item.TaxDeducted, item.NetPay))
            .SingleOrDefaultAsync(cancellationToken);
}
