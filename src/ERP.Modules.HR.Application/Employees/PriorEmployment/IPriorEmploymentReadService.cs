namespace ERP.Modules.HR.Application.Employees.PriorEmployment;

public interface IPriorEmploymentReadService
{
    Task<IReadOnlyList<PriorEmploymentDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
}
