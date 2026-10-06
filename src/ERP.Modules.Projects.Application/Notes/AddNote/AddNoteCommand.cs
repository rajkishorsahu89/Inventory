using MediatR;

namespace ERP.Modules.Projects.Application.Notes.AddNote;

public record AddNoteCommand(Guid ProjectId, string Text) : IRequest<Guid>;
