using ERP.Modules.Payroll.Application.Loans;
using ERP.Modules.Payroll.Domain.Loans;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence;

public class LoanReadService : ILoanReadService
{
    private readonly PayrollDbContext _db;

    public LoanReadService(PayrollDbContext db)
    {
        _db = db;
    }

    public async Task<LoanDto?> GetById(Guid id, CancellationToken cancellationToken)
        => await Project(_db.Loans.AsNoTracking().Where(l => l.Id == id))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<LoanDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await Project(_db.Loans.AsNoTracking()
                .Where(l => l.EmployeeId == employeeId)
                .OrderByDescending(l => l.RequestedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LoanDto>> GetPending(CancellationToken cancellationToken)
        => await Project(_db.Loans.AsNoTracking()
                .Where(l => l.Status == LoanStatus.Pending)
                .OrderBy(l => l.RequestedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LoanDto>> GetAll(CancellationToken cancellationToken)
        => await Project(_db.Loans.AsNoTracking().OrderByDescending(l => l.RequestedAt))
            .ToListAsync(cancellationToken);

    private static IQueryable<LoanDto> Project(IQueryable<Loan> query)
        => query.Select(l => new LoanDto(
            l.Id, l.EmployeeId, l.PrincipalAmount, l.MonthlyEmi, l.TenureMonths, l.InterestRateAnnual,
            l.Purpose, l.Status.ToString(), l.RequestedAt, l.DisbursedOn, l.OutstandingBalance));
}
