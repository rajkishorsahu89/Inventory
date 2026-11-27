using ERP.Modules.Projects.Application.Tasks.GetTasks;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence;

public class ProjectTaskReadService : IProjectTaskReadService
{
    private readonly ProjectsDbContext _db;

    public ProjectTaskReadService(ProjectsDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProjectTaskDto>> GetByProject(Guid projectId, CancellationToken cancellationToken)
        => await _db.Tasks
            .AsNoTracking()
            .Where(t => t.ProjectId == projectId)
            .OrderBy(t => t.CreatedAt)
            .Select(t => new ProjectTaskDto(
                t.Id, t.ProjectId, t.Title, t.Description,
                t.Status.ToString(), t.Priority.ToString(),
                t.AssigneeId, t.DueDate, t.DependsOnTaskId, t.CreatedAt))
            .ToListAsync(cancellationToken);
}
