using ERP.Modules.Projects.Application.Milestones.GetMilestones;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence;

public class MilestoneReadService : IMilestoneReadService
{
    private readonly ProjectsDbContext _db;

    public MilestoneReadService(ProjectsDbContext db) => _db = db;

    public async Task<IReadOnlyList<MilestoneDto>> GetByProject(Guid projectId, CancellationToken cancellationToken)
        => await _db.Milestones
            .AsNoTracking()
            .Where(m => m.ProjectId == projectId)
            .OrderBy(m => m.DueDate)
            .Select(m => new MilestoneDto(
                m.Id, m.ProjectId, m.Title, m.DueDate, m.CompletedAt, m.CreatedAt))
            .ToListAsync(cancellationToken);
}
