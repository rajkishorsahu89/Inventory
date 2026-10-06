using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.GetTaskComments;

public record GetTaskCommentsQuery(Guid ProjectId, Guid TaskId) : IRequest<IReadOnlyList<TaskCommentDto>>;
