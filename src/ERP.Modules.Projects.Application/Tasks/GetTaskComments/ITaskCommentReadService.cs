namespace ERP.Modules.Projects.Application.Tasks.GetTaskComments;

public interface ITaskCommentReadService
{
    Task<IReadOnlyList<TaskCommentDto>> GetByTask(Guid taskId, CancellationToken cancellationToken);
}
