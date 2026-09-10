using ERP.Modules.HR.Application.Departments;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class DepartmentReadService : IDepartmentReadService
{
    private readonly HrDbContext _db;

    public DepartmentReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<DepartmentDto>> GetAll(CancellationToken cancellationToken)
        => await _db.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto(d.Id, d.Name))
            .ToListAsync(cancellationToken);
}
