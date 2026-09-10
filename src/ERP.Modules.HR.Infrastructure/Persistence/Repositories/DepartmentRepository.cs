using ERP.Modules.HR.Domain.Departments;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class DepartmentRepository : IDepartmentRepository
{
    private readonly HrDbContext _db;

    public DepartmentRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<Department?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Departments.SingleOrDefaultAsync(d => d.Id == id, cancellationToken);

    public Task<bool> ExistsByName(Guid tenantId, string name, CancellationToken cancellationToken)
        => _db.Departments.AnyAsync(d => d.TenantId == tenantId && d.Name == name, cancellationToken);

    public Task Add(Department department, CancellationToken cancellationToken)
    {
        _db.Departments.Add(department);
        return Task.CompletedTask;
    }
}
