using ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;
using ERP.Modules.Payroll.Domain.SalaryStructures;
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
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return Project(_db.SalaryStructures
                .Where(s => s.EmployeeId == employeeId && s.EffectiveFrom <= today)
                .OrderByDescending(s => s.EffectiveFrom))
            .FirstOrDefaultAsync(cancellationToken);
    }

    // One row per employee — their currently-effective structure, not their full
    // revision history (a "Salary Structures" list showing every past raise as a
    // separate row would be confusing; history can be a per-employee detail view).
    public async Task<IReadOnlyList<SalaryStructureDto>> GetAll(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var current = _db.SalaryStructures
            .Where(s => s.EffectiveFrom <= today)
            .GroupBy(s => s.EmployeeId)
            .Select(g => new { EmployeeId = g.Key, EffectiveFrom = g.Max(s => s.EffectiveFrom) });

        var query =
            from s in _db.SalaryStructures
            join c in current on new { s.EmployeeId, s.EffectiveFrom } equals new { c.EmployeeId, c.EffectiveFrom }
            orderby s.EffectiveFrom descending
            select s;

        return await Project(query).ToListAsync(cancellationToken);
    }

    private static IQueryable<SalaryStructureDto> Project(IQueryable<SalaryStructure> source)
        => source.AsNoTracking().Select(s => new SalaryStructureDto(
            s.Id, s.EmployeeId, s.Basic, s.Hra, s.SpecialAllowance, s.Gross, s.EffectiveFrom,
            s.LtaAllowance, s.MobileAllowance, s.PetrolAllowance, s.DriverAllowance,
            s.ProfessionalImprovementAllowance, s.InternetAllowance, s.MealAllowance,
            s.EmployerPfContribution, s.CostToCompany, s.EmployerPfRatePct, s.NpsEmployerContributionPct));
}
