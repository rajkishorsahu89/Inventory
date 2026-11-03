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
    // Allowlisted rather than denylisted deliberately: Draft (unapproved figures)
    // and Discarded (should never have existed) must never surface here, and a
    // denylist would silently let Discarded leak through the moment that status
    // was added. Reversed stays visible — still part of the employee's pay
    // history, just superseded.
    public async Task<IReadOnlyList<PayslipSummaryDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await (
            from item in _db.Set<PayrollItem>().AsNoTracking().Where(i => i.EmployeeId == employeeId)
            join run in _db.PayrollRuns.AsNoTracking() on item.PayrollRunId equals run.Id
            where run.Status == PayrollRunStatus.Completed || run.Status == PayrollRunStatus.Reversed
            orderby run.RunDate descending
            select new PayslipSummaryDto(run.Id, run.PayPeriodMonth, run.PayPeriodYear, run.Status.ToString(), run.RunType.ToString(), run.RunDate, item.NetPay))
            .ToListAsync(cancellationToken);

    public async Task<PayslipDto?> GetForEmployeeAndRun(Guid employeeId, Guid payrollRunId, CancellationToken cancellationToken)
        => await (
            from item in _db.Set<PayrollItem>().AsNoTracking()
                .Where(i => i.EmployeeId == employeeId && i.PayrollRunId == payrollRunId)
            join run in _db.PayrollRuns.AsNoTracking() on item.PayrollRunId equals run.Id
            where run.Status == PayrollRunStatus.Completed || run.Status == PayrollRunStatus.Reversed
            select new PayslipDto(
                run.Id, run.PayPeriodMonth, run.PayPeriodYear, run.Status.ToString(), run.RunType.ToString(), run.RunDate,
                item.Basic, item.Hra, item.SpecialAllowance, item.GrossPay,
                item.PfEmployeeContribution, item.PfEmployerContribution, item.PensionContribution,
                item.EsiEmployeeDeduction, item.EsiEmployerContribution,
                item.TaxDeducted, item.ProfessionalTaxDeducted, item.LoanDeduction, item.ReimbursementAmount, item.BonusAmount,
                item.GratuityAmount, item.LeaveEncashmentAmount, item.LopDays, item.LopDeduction, item.NetPay,
                item.LtaAllowance, item.MobileAllowance, item.PetrolAllowance, item.DriverAllowance,
                item.ProfessionalImprovementAllowance, item.InternetAllowance, item.MealAllowance))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<PayslipDto>> GetAllForEmployeeAndFinancialYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
    {
        // FY spans April (month 4) of startYear through March (month 3) of startYear+1.
        var fyEndYear = financialYearStartYear + 1;
        return await (
            from item in _db.Set<PayrollItem>().AsNoTracking().Where(i => i.EmployeeId == employeeId)
            join run in _db.PayrollRuns.AsNoTracking() on item.PayrollRunId equals run.Id
            where (run.Status == PayrollRunStatus.Completed || run.Status == PayrollRunStatus.Reversed)
               && ((run.PayPeriodYear == financialYearStartYear && run.PayPeriodMonth >= 4)
                || (run.PayPeriodYear == fyEndYear && run.PayPeriodMonth <= 3))
            select new PayslipDto(
                run.Id, run.PayPeriodMonth, run.PayPeriodYear, run.Status.ToString(), run.RunType.ToString(), run.RunDate,
                item.Basic, item.Hra, item.SpecialAllowance, item.GrossPay,
                item.PfEmployeeContribution, item.PfEmployerContribution, item.PensionContribution,
                item.EsiEmployeeDeduction, item.EsiEmployerContribution,
                item.TaxDeducted, item.ProfessionalTaxDeducted, item.LoanDeduction, item.ReimbursementAmount, item.BonusAmount,
                item.GratuityAmount, item.LeaveEncashmentAmount, item.LopDays, item.LopDeduction, item.NetPay,
                item.LtaAllowance, item.MobileAllowance, item.PetrolAllowance, item.DriverAllowance,
                item.ProfessionalImprovementAllowance, item.InternetAllowance, item.MealAllowance))
            .ToListAsync(cancellationToken);
    }
}
