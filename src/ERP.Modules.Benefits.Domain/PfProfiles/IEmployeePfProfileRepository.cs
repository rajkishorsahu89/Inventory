namespace ERP.Modules.Benefits.Domain.PfProfiles;

public interface IEmployeePfProfileRepository
{
    Task<EmployeePfProfile?> GetByEmployeeId(Guid employeeId, CancellationToken cancellationToken);
    Task Add(EmployeePfProfile profile, CancellationToken cancellationToken);
}
