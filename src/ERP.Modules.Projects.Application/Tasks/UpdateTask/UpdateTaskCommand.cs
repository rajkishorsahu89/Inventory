using ERP.Modules.Projects.Domain.Tasks;
using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.UpdateTask;

public record UpdateTaskCommand(
    Guid ProjectId,
    Guid TaskId,
    string Title,
    string Description,
    TaskPriority Priority,
    Guid? AssigneeId,
    DateOnly? DueDate,
    Guid? DependsOnTaskId = null) : IRequest;
