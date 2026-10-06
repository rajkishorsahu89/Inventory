using ERP.Modules.Projects.Domain.Notes;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence.Repositories;

public class ProjectNoteRepository : IProjectNoteRepository
{
    private readonly ProjectsDbContext _db;

    public ProjectNoteRepository(ProjectsDbContext db) => _db = db;

    public Task Add(ProjectNote note, CancellationToken cancellationToken)
    {
        _db.Notes.Add(note);
        return Task.CompletedTask;
    }

    public Task<ProjectNote?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Notes.FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

    public void Remove(ProjectNote note) => _db.Notes.Remove(note);
}
