namespace ERP.Modules.HR.Application.EmployeeCases;

public interface IEmployeeCaseReadService
{
    Task<IReadOnlyList<EmployeeCaseDto>> GetAll(CancellationToken cancellationToken);
    Task<IReadOnlyList<EmployeeCaseDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
}
