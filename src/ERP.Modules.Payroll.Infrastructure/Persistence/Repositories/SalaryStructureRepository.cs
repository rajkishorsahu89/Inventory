using ERP.Modules.Payroll.Domain.SalaryStructures;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Repositories;

public class SalaryStructureRepository : ISalaryStructureRepository
{
    private readonly PayrollDbContext _db;

    public SalaryStructureRepository(PayrollDbContext db)
    {
        _db = db;
    }

    public Task<SalaryStructure?> GetByEmployeeId(Guid employeeId, CancellationToken cancellationToken)
        => _db.SalaryStructures.SingleOrDefaultAsync(s => s.EmployeeId == employeeId, cancellationToken);

    public Task Add(SalaryStructure salaryStructure, CancellationToken cancellationToken)
    {
        _db.SalaryStructures.Add(salaryStructure);
        return Task.CompletedTask;
    }
}
