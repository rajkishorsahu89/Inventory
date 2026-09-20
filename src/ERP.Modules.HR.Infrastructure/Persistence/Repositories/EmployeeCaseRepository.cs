using ERP.Modules.HR.Domain.EmployeeCases;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class EmployeeCaseRepository : IEmployeeCaseRepository
{
    private readonly HrDbContext _db;

    public EmployeeCaseRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<EmployeeCase?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.EmployeeCases.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task Add(EmployeeCase employeeCase, CancellationToken cancellationToken)
    {
        _db.EmployeeCases.Add(employeeCase);
        return Task.CompletedTask;
    }
}
