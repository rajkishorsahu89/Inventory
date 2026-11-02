using ERP.Modules.Payroll.Domain.Bonuses;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Repositories;

public class BonusRepository : IBonusRepository
{
    private readonly PayrollDbContext _db;

    public BonusRepository(PayrollDbContext db)
    {
        _db = db;
    }

    public Task<Bonus?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Bonuses.SingleOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Bonus>> GetUnpaidByEmployeeIds(IReadOnlyList<Guid> employeeIds, CancellationToken cancellationToken)
        => await _db.Bonuses
            .Where(b => employeeIds.Contains(b.EmployeeId) && b.Status == BonusStatus.Pending)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Bonus>> GetByPayrollRunId(Guid payrollRunId, CancellationToken cancellationToken)
        => await _db.Bonuses
            .Where(b => b.PayrollRunId == payrollRunId)
            .ToListAsync(cancellationToken);

    public Task Add(Bonus bonus, CancellationToken cancellationToken)
    {
        _db.Bonuses.Add(bonus);
        return Task.CompletedTask;
    }

    public Task Remove(Bonus bonus, CancellationToken cancellationToken)
    {
        _db.Bonuses.Remove(bonus);
        return Task.CompletedTask;
    }
}
