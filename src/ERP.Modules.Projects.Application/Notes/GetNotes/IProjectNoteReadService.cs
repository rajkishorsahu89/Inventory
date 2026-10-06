namespace ERP.Modules.Projects.Application.Notes.GetNotes;

public interface IProjectNoteReadService
{
    Task<IReadOnlyList<ProjectNoteDto>> GetByProject(Guid projectId, CancellationToken cancellationToken);
}
