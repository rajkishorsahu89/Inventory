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

    public Task<SalaryStructure?> GetCurrentByEmployeeId(Guid employeeId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return _db.SalaryStructures
            .Where(s => s.EmployeeId == employeeId && s.EffectiveFrom <= today)
            .OrderByDescending(s => s.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<bool> ExistsForEmployeeAndDate(Guid employeeId, DateOnly effectiveFrom, CancellationToken cancellationToken)
        => _db.SalaryStructures.AnyAsync(s => s.EmployeeId == employeeId && s.EffectiveFrom == effectiveFrom, cancellationToken);

    public Task<SalaryStructure?> GetByEmployeeAndDate(Guid employeeId, DateOnly effectiveFrom, CancellationToken cancellationToken)
        => _db.SalaryStructures.FirstOrDefaultAsync(s => s.EmployeeId == employeeId && s.EffectiveFrom == effectiveFrom, cancellationToken);

    public Task Add(SalaryStructure salaryStructure, CancellationToken cancellationToken)
    {
        _db.SalaryStructures.Add(salaryStructure);
        return Task.CompletedTask;
    }

    public Task Delete(SalaryStructure salaryStructure, CancellationToken cancellationToken)
    {
        _db.SalaryStructures.Remove(salaryStructure);
        return Task.CompletedTask;
    }
}
