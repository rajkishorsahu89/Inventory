namespace ERP.Modules.HR.Domain.EmployeeDependents;

public interface IEmployeeDependentRepository
{
    Task Add(EmployeeDependent dependent, CancellationToken cancellationToken);
    Task<EmployeeDependent?> GetById(Guid id, CancellationToken cancellationToken);
    Task Delete(EmployeeDependent dependent, CancellationToken cancellationToken);
}
