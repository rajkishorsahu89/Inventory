using ERP.Modules.Benefits.Domain.InsuranceEnrollments;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Benefits.Infrastructure.Persistence.Repositories;

public class InsuranceEnrollmentRepository : IInsuranceEnrollmentRepository
{
    private readonly BenefitsDbContext _db;

    public InsuranceEnrollmentRepository(BenefitsDbContext db)
    {
        _db = db;
    }

    public Task<InsuranceEnrollment?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.InsuranceEnrollments.SingleOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<bool> HasActiveEnrollment(Guid employeeId, Guid planId, CancellationToken cancellationToken)
        => _db.InsuranceEnrollments.AnyAsync(
            e => e.EmployeeId == employeeId && e.PlanId == planId && e.Status == InsuranceEnrollmentStatus.Active,
            cancellationToken);

    public Task Add(InsuranceEnrollment enrollment, CancellationToken cancellationToken)
    {
        _db.InsuranceEnrollments.Add(enrollment);
        return Task.CompletedTask;
    }
}
