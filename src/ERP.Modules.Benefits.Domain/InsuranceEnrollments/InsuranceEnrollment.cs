using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Benefits.Domain.InsuranceEnrollments;

// One employee's enrollment in one InsurancePlan — kept as a row per enrollment
// (not overwritten/removed on cancel) so an employee's coverage history stays
// visible, same "Cancelled is a status, not a delete" shape as
// EmployeePfProfile.OptOut.
public class InsuranceEnrollment : Entity
{
    public Guid EmployeeId { get; private set; }
    public Guid PlanId { get; private set; }
    public InsuranceEnrollmentStatus Status { get; private set; }
    public DateTime EnrolledAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }

    private InsuranceEnrollment()
    {
        // EF Core
    }

    public static InsuranceEnrollment Enrol(Guid tenantId, Guid employeeId, Guid planId)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            PlanId = planId,
            Status = InsuranceEnrollmentStatus.Active,
            EnrolledAt = DateTime.UtcNow
        };

    public void Cancel()
    {
        if (Status == InsuranceEnrollmentStatus.Cancelled)
            throw new DomainException("This enrollment is already cancelled.");

        Status = InsuranceEnrollmentStatus.Cancelled;
        CancelledAt = DateTime.UtcNow;
    }
}
