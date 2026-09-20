using ERP.Modules.HR.Application.EmployeeSkills;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class EmployeeSkillReadService : IEmployeeSkillReadService
{
    private readonly HrDbContext _db;

    public EmployeeSkillReadService(HrDbContext db)
    {
        _db = db;
    }

    // Ordering is applied to the joined-but-not-yet-projected shape, before the
    // final Select constructs the DTO record — EF can't translate an OrderBy
    // applied after a projection into a record.
    public async Task<IReadOnlyList<EmployeeSkillDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await _db.EmployeeSkills
            .AsNoTracking()
            .Where(es => es.EmployeeId == employeeId)
            .Join(_db.Skills, es => es.SkillId, s => s.Id, (es, s) => new { es, s })
            .OrderBy(x => x.s.Name)
            .Select(x => new EmployeeSkillDto(
                x.es.Id, x.es.EmployeeId, x.es.SkillId, x.s.Name, x.s.Category, x.es.Proficiency.ToString(), x.es.AssignedOn))
            .ToListAsync(cancellationToken);
}
