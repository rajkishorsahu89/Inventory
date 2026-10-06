using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.AddTaskComment;

public record AddTaskCommentCommand(Guid ProjectId, Guid TaskId, string Text) : IRequest<Guid>;
