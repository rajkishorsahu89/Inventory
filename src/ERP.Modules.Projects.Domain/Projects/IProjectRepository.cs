namespace ERP.Modules.Projects.Domain.Projects;

public interface IProjectRepository
{
    Task<Project?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(Project project, CancellationToken cancellationToken);
    Task Delete(Project project, CancellationToken cancellationToken);
    Task AddMember(ProjectMember member, CancellationToken cancellationToken);
}
