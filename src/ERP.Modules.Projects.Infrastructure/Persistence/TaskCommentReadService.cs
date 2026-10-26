using ERP.Modules.Projects.Application.Tasks.GetTaskComments;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence;

public class TaskCommentReadService : ITaskCommentReadService
{
    private readonly ProjectsDbContext _db;

    public TaskCommentReadService(ProjectsDbContext db) => _db = db;

    public async Task<IReadOnlyList<TaskCommentDto>> GetByTask(Guid taskId, CancellationToken cancellationToken)
        => await _db.TaskComments
            .AsNoTracking()
            .Where(c => c.TaskId == taskId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new TaskCommentDto(c.Id, c.TaskId, c.Text, c.AuthorId, c.AuthorName, c.CreatedAt))
            .ToListAsync(cancellationToken);
}
