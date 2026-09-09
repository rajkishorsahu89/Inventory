namespace ERP.Modules.HR.Domain.Employees;

// Port — no EF Core reference in this project (enforced by ERP.Architecture.Tests).
public interface IEmployeeRepository
{
    Task<Employee?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(Employee employee, CancellationToken cancellationToken);
}
