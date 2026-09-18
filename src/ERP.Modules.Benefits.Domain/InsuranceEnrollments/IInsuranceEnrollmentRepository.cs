namespace ERP.Modules.Benefits.Domain.InsuranceEnrollments;

public interface IInsuranceEnrollmentRepository
{
    Task<InsuranceEnrollment?> GetById(Guid id, CancellationToken cancellationToken);

    // Guards EnrolInInsuranceCommandHandler against a second active enrollment in
    // the same plan — re-enrolling after a cancelled one is fine, a duplicate
    // active one isn't.
    Task<bool> HasActiveEnrollment(Guid employeeId, Guid planId, CancellationToken cancellationToken);

    Task Add(InsuranceEnrollment enrollment, CancellationToken cancellationToken);
}
