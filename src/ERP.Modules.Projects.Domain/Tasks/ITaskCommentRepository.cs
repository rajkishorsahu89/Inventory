namespace ERP.Modules.Projects.Domain.Tasks;

public interface ITaskCommentRepository
{
    Task Add(TaskComment comment, CancellationToken cancellationToken);
    Task<TaskComment?> GetById(Guid id, CancellationToken cancellationToken);
    void Remove(TaskComment comment);
}
