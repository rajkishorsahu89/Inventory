using MediatR;

namespace ERP.Modules.Projects.Application.Notes.UpdateNote;

public record UpdateNoteCommand(Guid ProjectId, Guid NoteId, string Text) : IRequest;
