using ERP.Modules.HR.Domain.Skills;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class EmployeeSkillRepository : IEmployeeSkillRepository
{
    private readonly HrDbContext _db;

    public EmployeeSkillRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<EmployeeSkill?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.EmployeeSkills.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<EmployeeSkill?> GetByEmployeeAndSkill(Guid employeeId, Guid skillId, CancellationToken cancellationToken)
        => _db.EmployeeSkills.SingleOrDefaultAsync(s => s.EmployeeId == employeeId && s.SkillId == skillId, cancellationToken);

    public Task<bool> AnyForSkill(Guid skillId, CancellationToken cancellationToken)
        => _db.EmployeeSkills.AnyAsync(s => s.SkillId == skillId, cancellationToken);

    public Task Add(EmployeeSkill employeeSkill, CancellationToken cancellationToken)
    {
        _db.EmployeeSkills.Add(employeeSkill);
        return Task.CompletedTask;
    }

    public Task Remove(EmployeeSkill employeeSkill, CancellationToken cancellationToken)
    {
        _db.EmployeeSkills.Remove(employeeSkill);
        return Task.CompletedTask;
    }
}
