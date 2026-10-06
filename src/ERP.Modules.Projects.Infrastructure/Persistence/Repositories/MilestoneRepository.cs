using ERP.Modules.Projects.Domain.Milestones;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence.Repositories;

public class MilestoneRepository : IMilestoneRepository
{
    private readonly ProjectsDbContext _db;

    public MilestoneRepository(ProjectsDbContext db) => _db = db;

    public Task<Milestone?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Milestones.SingleOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task Add(Milestone milestone, CancellationToken cancellationToken)
    {
        _db.Milestones.Add(milestone);
        return Task.CompletedTask;
    }

    public void Remove(Milestone milestone) => _db.Milestones.Remove(milestone);
}
