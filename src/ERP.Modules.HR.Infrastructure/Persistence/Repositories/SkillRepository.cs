using ERP.Modules.HR.Domain.Skills;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class SkillRepository : ISkillRepository
{
    private readonly HrDbContext _db;

    public SkillRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<Skill?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Skills.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<Skill?> GetByName(Guid tenantId, string name, CancellationToken cancellationToken)
        => _db.Skills.SingleOrDefaultAsync(s => s.TenantId == tenantId && s.Name.ToLower() == name.ToLower(), cancellationToken);

    public Task<bool> ExistsByName(Guid tenantId, string name, CancellationToken cancellationToken)
        => _db.Skills.AnyAsync(s => s.TenantId == tenantId && s.Name == name, cancellationToken);

    public Task Add(Skill skill, CancellationToken cancellationToken)
    {
        _db.Skills.Add(skill);
        return Task.CompletedTask;
    }

    public Task Remove(Skill skill, CancellationToken cancellationToken)
    {
        _db.Skills.Remove(skill);
        return Task.CompletedTask;
    }
}
