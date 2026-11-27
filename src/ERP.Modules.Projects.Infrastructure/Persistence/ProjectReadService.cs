using ERP.Modules.Projects.Application.Projects.GetProjects;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence;

public class ProjectReadService : IProjectReadService
{
    private readonly ProjectsDbContext _db;

    public ProjectReadService(ProjectsDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProjectDto>> GetAll(CancellationToken cancellationToken)
        => await _db.Projects
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new ProjectDto(
                p.Id, p.Name, p.Description, p.Status.ToString(), p.StartDate, p.EndDate,
                p.Budget, p.OwnerId, p.ContractId, p.SalesOrderId,
                p.Members.Select(m => m.UserId).ToList(),
                p.CreatedAt))
            .ToListAsync(cancellationToken);

    public Task<ProjectDto?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Projects
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProjectDto(
                p.Id, p.Name, p.Description, p.Status.ToString(), p.StartDate, p.EndDate,
                p.Budget, p.OwnerId, p.ContractId, p.SalesOrderId,
                p.Members.Select(m => m.UserId).ToList(),
                p.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);
}
