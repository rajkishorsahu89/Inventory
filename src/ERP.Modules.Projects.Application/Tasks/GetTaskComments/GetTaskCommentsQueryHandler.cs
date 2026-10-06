using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.GetTaskComments;

public class GetTaskCommentsQueryHandler : IRequestHandler<GetTaskCommentsQuery, IReadOnlyList<TaskCommentDto>>
{
    private readonly ITaskCommentReadService _readService;

    public GetTaskCommentsQueryHandler(ITaskCommentReadService readService) => _readService = readService;

    public Task<IReadOnlyList<TaskCommentDto>> Handle(GetTaskCommentsQuery request, CancellationToken cancellationToken)
        => _readService.GetByTask(request.TaskId, cancellationToken);
}
