namespace ERP.Modules.Projects.Application.Notes.GetNotes;

public record ProjectNoteDto(Guid Id, Guid ProjectId, string Text, string AuthorName, DateTime CreatedAt);
