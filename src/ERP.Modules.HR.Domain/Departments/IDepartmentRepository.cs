namespace ERP.Modules.HR.Domain.Departments;

public interface IDepartmentRepository
{
    Task<Department?> GetById(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsByName(Guid tenantId, string name, Guid? excludeId, CancellationToken cancellationToken);
    Task Add(Department department, CancellationToken cancellationToken);
    Task Remove(Department department, CancellationToken cancellationToken);
}
