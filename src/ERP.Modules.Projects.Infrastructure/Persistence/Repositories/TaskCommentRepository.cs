using ERP.Modules.Projects.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence.Repositories;

public class TaskCommentRepository : ITaskCommentRepository
{
    private readonly ProjectsDbContext _db;

    public TaskCommentRepository(ProjectsDbContext db) => _db = db;

    public Task Add(TaskComment comment, CancellationToken cancellationToken)
    {
        _db.TaskComments.Add(comment);
        return Task.CompletedTask;
    }

    public Task<TaskComment?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.TaskComments.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public void Remove(TaskComment comment) => _db.TaskComments.Remove(comment);
}
