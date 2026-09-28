using ERP.Modules.Payroll.Application.Reimbursements;
using ERP.Modules.Payroll.Domain.Reimbursements;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence;

public class ReimbursementClaimReadService : IReimbursementClaimReadService
{
    private readonly PayrollDbContext _db;

    public ReimbursementClaimReadService(PayrollDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ReimbursementClaimDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await Project(_db.ReimbursementClaims.AsNoTracking()
                .Where(c => c.EmployeeId == employeeId)
                .OrderByDescending(c => c.RequestedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ReimbursementClaimDto>> GetPending(CancellationToken cancellationToken)
        => await Project(_db.ReimbursementClaims.AsNoTracking()
                .Where(c => c.Status == ReimbursementStatus.Pending)
                .OrderBy(c => c.RequestedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ReimbursementClaimDto>> GetAll(CancellationToken cancellationToken)
        => await Project(_db.ReimbursementClaims.AsNoTracking().OrderByDescending(c => c.RequestedAt))
            .ToListAsync(cancellationToken);

    private IQueryable<ReimbursementClaimDto> Project(IQueryable<ReimbursementClaim> query)
        => query.Select(c => new ReimbursementClaimDto(
            c.Id, c.EmployeeId, c.Category.ToString(), c.Amount, c.ClaimDate, c.Description, c.InvoiceNumber, c.BillDate,
            c.Status.ToString(), c.RequestedAt,
            c.Status == ReimbursementStatus.Approved && c.DecidedBy == null,
            _db.ReimbursementReceipts.Count(r => r.ClaimId == c.Id)));
}
