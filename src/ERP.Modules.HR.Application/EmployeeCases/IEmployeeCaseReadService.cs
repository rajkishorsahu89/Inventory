namespace ERP.Modules.HR.Application.EmployeeCases;

public interface IEmployeeCaseReadService
{
    Task<EmployeeCaseDto?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<EmployeeCaseDto>> GetAll(CancellationToken cancellationToken);
    Task<IReadOnlyList<EmployeeCaseDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
}
