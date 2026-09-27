using ERP.Modules.HR.Domain.Employees;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly HrDbContext _db;

    public EmployeeRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<Employee?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Employees.SingleOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task Add(Employee employee, CancellationToken cancellationToken)
    {
        _db.Employees.Add(employee);
        return Task.CompletedTask; // SaveChanges happens via IUnitOfWork in the command handler
    }

    public Task<bool> AnyWithDepartmentId(Guid departmentId, CancellationToken cancellationToken)
        => _db.Employees.AnyAsync(e => e.DepartmentId == departmentId, cancellationToken);

    public Task<bool> AnyWithDesignationId(Guid designationId, CancellationToken cancellationToken)
        => _db.Employees.AnyAsync(e => e.DesignationId == designationId, cancellationToken);

    public Task<bool> AnyWithBranchId(Guid branchId, CancellationToken cancellationToken)
        => _db.Employees.AnyAsync(e => e.BranchId == branchId, cancellationToken);

    public Task<bool> AnyWithShiftId(Guid shiftId, CancellationToken cancellationToken)
        => _db.Employees.AnyAsync(e => e.ShiftId == shiftId, cancellationToken);

    public Task<int> Count(CancellationToken cancellationToken)
        => _db.Employees.CountAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetLinkedUserIdsForAudience(Guid? departmentId, Guid? branchId, CancellationToken cancellationToken)
        => await _db.Employees
            .Where(e => e.UserId != null)
            .Where(e => (departmentId == null || e.DepartmentId == departmentId) && (branchId == null || e.BranchId == branchId))
            .Select(e => e.UserId!.Value)
            .ToListAsync(cancellationToken);
}
