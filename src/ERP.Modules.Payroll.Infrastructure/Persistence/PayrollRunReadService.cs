using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRuns;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence;

public class PayrollRunReadService : IPayrollRunReadService
{
    private readonly PayrollDbContext _db;

    public PayrollRunReadService(PayrollDbContext db)
    {
        _db = db;
    }

    public async Task<PayrollRunDto?> GetById(Guid id, CancellationToken cancellationToken)
    {
        var run = await _db.PayrollRuns
            .AsNoTracking()
            .Include(r => r.Items)
            .SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (run is null)
            return null;

        var items = run.Items
            .Select(i => new PayrollItemDto(
                i.Id, i.EmployeeId, i.Basic, i.Hra, i.SpecialAllowance, i.GrossPay, i.PfEmployeeContribution, i.PfEmployerContribution,
                i.PensionContribution, i.EsiEmployeeDeduction, i.EsiEmployerContribution,
                i.TaxDeducted, i.ProfessionalTaxDeducted, i.LoanDeduction, i.LoanId, i.ReimbursementAmount, i.BonusAmount,
                i.GratuityAmount, i.LeaveEncashmentAmount, i.LopDays, i.LopDeduction, i.NetPay))
            .ToList();

        return new PayrollRunDto(
            run.Id, run.PayPeriodMonth, run.PayPeriodYear, run.Status.ToString(), run.RunType.ToString(), run.Reason, run.RunDate,
            run.RunByUserId, run.ApprovedByUserId, run.ApprovedAt, run.IsLocked, run.LockedAt, items);
    }

    public async Task<IReadOnlyList<PayrollRunSummaryDto>> GetAll(CancellationToken cancellationToken)
        => await _db.PayrollRuns
            .AsNoTracking()
            .OrderByDescending(r => r.RunDate)
            .Select(r => new PayrollRunSummaryDto(
                r.Id, r.PayPeriodMonth, r.PayPeriodYear, r.Status.ToString(), r.RunType.ToString(), r.RunDate,
                r.Items.Count, r.Items.Sum(i => i.NetPay), r.IsLocked))
            .ToListAsync(cancellationToken);
}
