using ERP.Modules.HR.Domain.EmployeeDependents;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class EmployeeDependentRepository : IEmployeeDependentRepository
{
    private readonly HrDbContext _db;

    public EmployeeDependentRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task Add(EmployeeDependent dependent, CancellationToken cancellationToken)
    {
        _db.EmployeeDependents.Add(dependent);
        return Task.CompletedTask;
    }

    public Task<EmployeeDependent?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.EmployeeDependents.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public Task Delete(EmployeeDependent dependent, CancellationToken cancellationToken)
    {
        _db.EmployeeDependents.Remove(dependent);
        return Task.CompletedTask;
    }
}
