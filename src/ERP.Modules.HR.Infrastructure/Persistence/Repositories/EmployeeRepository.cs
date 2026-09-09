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
}
