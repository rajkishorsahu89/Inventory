namespace ERP.Modules.Benefits.Application.InsuranceEnrollments;

public interface IEnrollmentReadService
{
    Task<IReadOnlyList<EnrollmentDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
    Task<IReadOnlyList<EnrollmentDto>> GetAll(CancellationToken cancellationToken);
}
