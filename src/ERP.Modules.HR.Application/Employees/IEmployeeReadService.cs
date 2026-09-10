namespace ERP.Modules.HR.Application.Employees;

// Read-side port. Implemented in Infrastructure with AsNoTracking + projection —
// no aggregate hydration for a query that never needs Domain invariants.
public interface IEmployeeReadService
{
    Task<IReadOnlyList<EmployeeDto>> GetAll(CancellationToken cancellationToken);
    Task<EmployeeDto?> GetByUserId(Guid userId, CancellationToken cancellationToken);
    Task<EmployeeDto?> GetById(Guid id, CancellationToken cancellationToken);
}
