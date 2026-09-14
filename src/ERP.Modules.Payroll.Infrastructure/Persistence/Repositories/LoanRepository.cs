using ERP.Modules.Payroll.Domain.Loans;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Repositories;

public class LoanRepository : ILoanRepository
{
    private readonly PayrollDbContext _db;

    public LoanRepository(PayrollDbContext db)
    {
        _db = db;
    }

    public Task<Loan?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Loans.SingleOrDefaultAsync(l => l.Id == id, cancellationToken);

    public Task<bool> HasActiveLoan(Guid employeeId, CancellationToken cancellationToken)
        => _db.Loans.AnyAsync(l => l.EmployeeId == employeeId && l.Status == LoanStatus.Active, cancellationToken);

    public async Task<IReadOnlyList<Loan>> GetActiveByEmployeeIds(IReadOnlyList<Guid> employeeIds, CancellationToken cancellationToken)
        => await _db.Loans
            .Where(l => employeeIds.Contains(l.EmployeeId) && l.Status == LoanStatus.Active)
            .ToListAsync(cancellationToken);

    public Task Add(Loan loan, CancellationToken cancellationToken)
    {
        _db.Loans.Add(loan);
        return Task.CompletedTask;
    }
}
