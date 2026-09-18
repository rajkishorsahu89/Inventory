using ERP.Modules.Benefits.Application.InsuranceEnrollments;
using ERP.Modules.Benefits.Domain.InsuranceEnrollments;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Benefits.Infrastructure.Persistence;

public class EnrollmentReadService : IEnrollmentReadService
{
    private readonly BenefitsDbContext _db;

    public EnrollmentReadService(BenefitsDbContext db)
    {
        _db = db;
    }

    // Ordering is applied before projecting, not after — same fix as
    // AttendanceReadService.Project: EF Core can't translate an OrderBy applied to
    // the already-projected DTO shape, since it tries to reconstruct the record
    // just to read one property back out of it.
    public async Task<IReadOnlyList<EnrollmentDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await Project(_db.InsuranceEnrollments
                .Where(e => e.EmployeeId == employeeId)
                .OrderByDescending(e => e.EnrolledAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<EnrollmentDto>> GetAll(CancellationToken cancellationToken)
        => await Project(_db.InsuranceEnrollments.OrderByDescending(e => e.EnrolledAt))
            .ToListAsync(cancellationToken);

    private IQueryable<EnrollmentDto> Project(IQueryable<InsuranceEnrollment> source)
        => source
            .AsNoTracking()
            .Join(_db.InsurancePlans.AsNoTracking(), e => e.PlanId, p => p.Id, (e, p) => new EnrollmentDto(
                e.Id, e.EmployeeId, e.PlanId, p.Name, p.Type.ToString(), p.MonthlyPremium,
                e.Status.ToString(), e.EnrolledAt, e.CancelledAt));
}
