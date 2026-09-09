using ERP.Modules.HR.Application.Employees;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class EmployeeReadService : IEmployeeReadService
{
    private readonly HrDbContext _db;

    public EmployeeReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<EmployeeDto>> GetAll(CancellationToken cancellationToken)
        => await _db.Employees
            .AsNoTracking()
            .Select(e => new EmployeeDto(e.Id, e.FirstName, e.LastName, e.Email, e.DateOfJoining, e.Status.ToString()))
            .ToListAsync(cancellationToken);

    public async Task<EmployeeDto?> GetByUserId(Guid userId, CancellationToken cancellationToken)
        => await _db.Employees
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .Select(e => new EmployeeDto(e.Id, e.FirstName, e.LastName, e.Email, e.DateOfJoining, e.Status.ToString()))
            .SingleOrDefaultAsync(cancellationToken);
}
