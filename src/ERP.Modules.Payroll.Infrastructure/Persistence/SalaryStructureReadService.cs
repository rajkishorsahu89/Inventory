using ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence;

public class SalaryStructureReadService : ISalaryStructureReadService
{
    private readonly PayrollDbContext _db;

    public SalaryStructureReadService(PayrollDbContext db)
    {
        _db = db;
    }

    public Task<SalaryStructureDto?> GetByEmployeeId(Guid employeeId, CancellationToken cancellationToken)
        => _db.SalaryStructures
            .AsNoTracking()
            .Where(s => s.EmployeeId == employeeId)
            .Select(s => new SalaryStructureDto(s.Id, s.EmployeeId, s.Basic, s.Hra, s.SpecialAllowance, s.Gross, s.EffectiveFrom))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<SalaryStructureDto>> GetAll(CancellationToken cancellationToken)
        => await _db.SalaryStructures
            .AsNoTracking()
            .OrderByDescending(s => s.EffectiveFrom)
            .Select(s => new SalaryStructureDto(s.Id, s.EmployeeId, s.Basic, s.Hra, s.SpecialAllowance, s.Gross, s.EffectiveFrom))
            .ToListAsync(cancellationToken);
}
