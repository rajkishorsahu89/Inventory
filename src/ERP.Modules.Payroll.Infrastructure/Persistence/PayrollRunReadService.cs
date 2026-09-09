using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;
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
                i.Id, i.EmployeeId, i.GrossPay, i.PfEmployeeContribution, i.PfEmployerContribution,
                i.PensionContribution, i.TaxDeducted, i.NetPay))
            .ToList();

        return new PayrollRunDto(run.Id, run.PayPeriodMonth, run.PayPeriodYear, run.Status.ToString(), run.RunDate, items);
    }
}
