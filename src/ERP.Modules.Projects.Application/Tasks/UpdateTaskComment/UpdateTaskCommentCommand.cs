using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.UpdateTaskComment;

public record UpdateTaskCommentCommand(Guid ProjectId, Guid TaskId, Guid CommentId, string Text) : IRequest;
