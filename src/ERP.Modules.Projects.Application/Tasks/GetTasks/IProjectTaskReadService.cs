namespace ERP.Modules.Projects.Application.Tasks.GetTasks;

public interface IProjectTaskReadService
{
    Task<IReadOnlyList<ProjectTaskDto>> GetByProject(Guid projectId, CancellationToken cancellationToken);
}
