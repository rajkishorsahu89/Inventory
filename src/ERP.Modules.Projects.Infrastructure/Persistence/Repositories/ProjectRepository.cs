using ERP.Modules.Projects.Domain.Projects;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence.Repositories;

public class ProjectRepository : IProjectRepository
{
    private readonly ProjectsDbContext _db;

    public ProjectRepository(ProjectsDbContext db) => _db = db;

    public Task<Project?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Projects.Include(p => p.Members).SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task Add(Project project, CancellationToken cancellationToken)
    {
        _db.Projects.Add(project);
        return Task.CompletedTask;
    }

    public Task Delete(Project project, CancellationToken cancellationToken)
    {
        _db.Projects.Remove(project);
        return Task.CompletedTask;
    }

    public Task AddMember(ProjectMember member, CancellationToken cancellationToken)
    {
        _db.ProjectMembers.Add(member);
        return Task.CompletedTask;
    }
}
