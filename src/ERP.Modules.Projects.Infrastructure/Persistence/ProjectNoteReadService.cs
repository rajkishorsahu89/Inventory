using ERP.Modules.Projects.Application.Notes.GetNotes;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence;

public class ProjectNoteReadService : IProjectNoteReadService
{
    private readonly ProjectsDbContext _db;

    public ProjectNoteReadService(ProjectsDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProjectNoteDto>> GetByProject(Guid projectId, CancellationToken cancellationToken)
        => await _db.Notes
            .AsNoTracking()
            .Where(n => n.ProjectId == projectId)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new ProjectNoteDto(n.Id, n.ProjectId, n.Text, n.AuthorName, n.CreatedAt))
            .ToListAsync(cancellationToken);
}
