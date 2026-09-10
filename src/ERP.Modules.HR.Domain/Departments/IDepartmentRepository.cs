namespace ERP.Modules.HR.Domain.Departments;

public interface IDepartmentRepository
{
    Task<Department?> GetById(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsByName(Guid tenantId, string name, CancellationToken cancellationToken);
    Task Add(Department department, CancellationToken cancellationToken);
}
