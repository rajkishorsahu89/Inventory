using MediatR;

namespace ERP.Modules.Projects.Application.Notes.DeleteNote;

public record DeleteNoteCommand(Guid ProjectId, Guid NoteId) : IRequest;
