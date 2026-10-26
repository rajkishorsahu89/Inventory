namespace ERP.Modules.Projects.Application.Tasks.GetTaskComments;

public record TaskCommentDto(Guid Id, Guid TaskId, string Text, Guid AuthorId, string AuthorName, DateTime CreatedAt);
