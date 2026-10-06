using ERP.Modules.Projects.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence.Repositories;

public class ProjectTaskRepository : IProjectTaskRepository
{
    private readonly ProjectsDbContext _db;

    public ProjectTaskRepository(ProjectsDbContext db) => _db = db;

    public Task<ProjectTask?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Tasks.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task Add(ProjectTask task, CancellationToken cancellationToken)
    {
        _db.Tasks.Add(task);
        return Task.CompletedTask;
    }

    public void Remove(ProjectTask task) => _db.Tasks.Remove(task);
}
