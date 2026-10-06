using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.DeleteTaskComment;

public record DeleteTaskCommentCommand(Guid ProjectId, Guid TaskId, Guid CommentId) : IRequest;
