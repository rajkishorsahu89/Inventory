using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.GetTasks;

public class GetTasksQueryHandler : IRequestHandler<GetTasksQuery, IReadOnlyList<ProjectTaskDto>>
{
    private readonly IProjectTaskReadService _readService;

    public GetTasksQueryHandler(IProjectTaskReadService readService) => _readService = readService;

    public Task<IReadOnlyList<ProjectTaskDto>> Handle(GetTasksQuery request, CancellationToken cancellationToken)
        => _readService.GetByProject(request.ProjectId, cancellationToken);
}
