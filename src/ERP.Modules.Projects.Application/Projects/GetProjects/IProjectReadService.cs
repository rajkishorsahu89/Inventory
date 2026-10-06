namespace ERP.Modules.Projects.Application.Projects.GetProjects;

public interface IProjectReadService
{
    Task<IReadOnlyList<ProjectDto>> GetAll(CancellationToken cancellationToken);
    Task<ProjectDto?> GetById(Guid id, CancellationToken cancellationToken);
}
