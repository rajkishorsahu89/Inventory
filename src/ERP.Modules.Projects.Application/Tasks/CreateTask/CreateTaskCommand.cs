using ERP.Modules.Projects.Domain.Tasks;
using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.CreateTask;

public record CreateTaskCommand(
    Guid ProjectId,
    string Title,
    string Description,
    TaskPriority Priority,
    Guid? AssigneeId,
    DateOnly? DueDate,
    ProjectTaskStatus Status = ProjectTaskStatus.ToDo,
    Guid? DependsOnTaskId = null) : IRequest<Guid>;
