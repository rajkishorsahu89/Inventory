using ERP.Modules.HR.Application.Skills;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class SkillReadService : ISkillReadService
{
    private readonly HrDbContext _db;

    public SkillReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<SkillDto>> GetAll(CancellationToken cancellationToken)
        => await _db.Skills
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SkillDto(s.Id, s.Name, s.Category))
            .ToListAsync(cancellationToken);
}
