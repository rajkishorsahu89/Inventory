namespace ERP.Modules.Projects.Domain.Tasks;

public interface IProjectTaskRepository
{
    Task<ProjectTask?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(ProjectTask task, CancellationToken cancellationToken);
    void Remove(ProjectTask task);
}

