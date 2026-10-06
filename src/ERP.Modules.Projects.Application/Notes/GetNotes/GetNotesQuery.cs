using MediatR;

namespace ERP.Modules.Projects.Application.Notes.GetNotes;

public record GetNotesQuery(Guid ProjectId) : IRequest<IReadOnlyList<ProjectNoteDto>>;
