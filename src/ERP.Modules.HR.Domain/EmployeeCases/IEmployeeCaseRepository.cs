namespace ERP.Modules.HR.Domain.EmployeeCases;

public interface IEmployeeCaseRepository
{
    Task<EmployeeCase?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(EmployeeCase employeeCase, CancellationToken cancellationToken);
}
