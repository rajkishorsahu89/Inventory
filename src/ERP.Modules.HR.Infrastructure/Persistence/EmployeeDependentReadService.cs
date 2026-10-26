using ERP.Modules.HR.Application.Employees.Dependents;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class EmployeeDependentReadService : IEmployeeDependentReadService
{
    private readonly HrDbContext _db;

    public EmployeeDependentReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<EmployeeDependentDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await _db.EmployeeDependents
            .AsNoTracking()
            .Where(d => d.EmployeeId == employeeId)
            .OrderBy(d => d.Name)
            .Select(d => new EmployeeDependentDto(d.Id, d.Name, d.Relationship, d.DateOfBirth, d.Gender))
            .ToListAsync(cancellationToken);
}
