using ERP.Modules.Payroll.Domain.Reimbursements;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Repositories;

public class ReimbursementClaimRepository : IReimbursementClaimRepository
{
    private readonly PayrollDbContext _db;

    public ReimbursementClaimRepository(PayrollDbContext db)
    {
        _db = db;
    }

    public Task<ReimbursementClaim?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.ReimbursementClaims.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ReimbursementClaim>> GetApprovedUnpaidByEmployeeIds(IReadOnlyList<Guid> employeeIds, CancellationToken cancellationToken)
        => await _db.ReimbursementClaims
            .Where(c => employeeIds.Contains(c.EmployeeId) && c.Status == ReimbursementStatus.Approved)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ReimbursementClaim>> GetByPayrollRunId(Guid payrollRunId, CancellationToken cancellationToken)
        => await _db.ReimbursementClaims
            .Where(c => c.PayrollRunId == payrollRunId)
            .ToListAsync(cancellationToken);

    public Task Add(ReimbursementClaim claim, CancellationToken cancellationToken)
    {
        _db.ReimbursementClaims.Add(claim);
        return Task.CompletedTask;
    }
}
