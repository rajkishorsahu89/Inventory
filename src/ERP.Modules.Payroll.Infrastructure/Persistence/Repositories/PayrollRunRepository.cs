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
}
