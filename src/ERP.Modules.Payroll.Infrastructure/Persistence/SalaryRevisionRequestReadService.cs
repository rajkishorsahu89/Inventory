using ERP.Modules.Payroll.Application.SalaryRevisions;
using ERP.Modules.Payroll.Domain.SalaryRevisions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence;

public class SalaryRevisionRequestReadService : ISalaryRevisionRequestReadService
{
    private readonly PayrollDbContext _db;

    public SalaryRevisionRequestReadService(PayrollDbContext db)
    {
        _db = db;
    }

    public async Task<SalaryRevisionRequestDto?> GetById(Guid id, CancellationToken cancellationToken)
        => await Project(_db.SalaryRevisionRequests.Where(r => r.Id == id)).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<SalaryRevisionRequestDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await Project(_db.SalaryRevisionRequests.Where(r => r.EmployeeId == employeeId).OrderByDescending(r => r.RequestedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SalaryRevisionRequestDto>> GetPending(CancellationToken cancellationToken)
        => await Project(_db.SalaryRevisionRequests.Where(r => r.Status == SalaryRevisionStatus.Pending).OrderBy(r => r.RequestedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SalaryRevisionRequestDto>> GetRequestedByUser(Guid userId, CancellationToken cancellationToken)
        => await Project(_db.SalaryRevisionRequests.Where(r => r.RequestedByUserId == userId).OrderByDescending(r => r.RequestedAt))
            .ToListAsync(cancellationToken);

    // Ordering is applied to the raw entity queryable (the Where/OrderBy chain
    // passed in) before this Select projects into the DTO — EF can't translate an
    // OrderBy applied after a projection.
    private static IQueryable<SalaryRevisionRequestDto> Project(IQueryable<SalaryRevisionRequest> query)
        => query.AsNoTracking().Select(r => new SalaryRevisionRequestDto(
            r.Id, r.EmployeeId, r.RequestedByUserId,
            r.CurrentBasic, r.CurrentHra, r.CurrentSpecialAllowance, r.CurrentBasic + r.CurrentHra + r.CurrentSpecialAllowance,
            r.ProposedBasic, r.ProposedHra, r.ProposedSpecialAllowance, r.ProposedBasic + r.ProposedHra + r.ProposedSpecialAllowance,
            r.EffectiveFrom, r.Reason, r.Status.ToString(), r.RequestedAt, r.DecidedBy, r.DecidedAt, r.RejectionReason));
}
