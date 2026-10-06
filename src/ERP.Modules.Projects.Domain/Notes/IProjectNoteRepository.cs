namespace ERP.Modules.Projects.Domain.Notes;

public interface IProjectNoteRepository
{
    Task Add(ProjectNote note, CancellationToken cancellationToken);
    Task<ProjectNote?> GetById(Guid id, CancellationToken cancellationToken);
    void Remove(ProjectNote note);
}
