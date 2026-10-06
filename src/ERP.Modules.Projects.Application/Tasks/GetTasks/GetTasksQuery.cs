using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.GetTasks;

public record GetTasksQuery(Guid ProjectId) : IRequest<IReadOnlyList<ProjectTaskDto>>;
