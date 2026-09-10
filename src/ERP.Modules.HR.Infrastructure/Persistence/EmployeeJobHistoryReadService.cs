using ERP.Modules.HR.Application.Employees.JobHistory;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class EmployeeJobHistoryReadService : IEmployeeJobHistoryReadService
{
    private readonly HrDbContext _db;

    public EmployeeJobHistoryReadService(HrDbContext db)
    {
        _db = db;
    }

    // Ordering is applied before the joins/Select, not after — EF Core can't
    // translate an OrderBy against the already-projected DTO shape (see
    // EmployeeReadService/LeaveRequestReadService for the same fix).
    public async Task<IReadOnlyList<EmployeeJobHistoryDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await (
            from h in _db.EmployeeJobHistoryEntries.AsNoTracking()
                .Where(h => h.EmployeeId == employeeId)
                .OrderByDescending(h => h.EffectiveDate)
            join d in _db.Departments.AsNoTracking() on h.DepartmentId equals d.Id into departments
            from d in departments.DefaultIfEmpty()
            join des in _db.Designations.AsNoTracking() on h.DesignationId equals des.Id into designations
            from des in designations.DefaultIfEmpty()
            join b in _db.Branches.AsNoTracking() on h.BranchId equals b.Id into branches
            from b in branches.DefaultIfEmpty()
            join m in _db.Employees.AsNoTracking() on h.ManagerId equals m.Id into managers
            from m in managers.DefaultIfEmpty()
            select new EmployeeJobHistoryDto(
                h.Id, h.EffectiveDate,
                h.DepartmentId, d != null ? d.Name : null,
                h.DesignationId, des != null ? des.Name : null,
                h.BranchId, b != null ? b.Name : null,
                h.ManagerId, m != null ? m.FirstName + " " + m.LastName : null,
                h.ChangeReason))
            .ToListAsync(cancellationToken);
}
