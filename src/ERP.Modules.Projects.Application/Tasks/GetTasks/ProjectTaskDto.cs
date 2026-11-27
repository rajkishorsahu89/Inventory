namespace ERP.Modules.Projects.Application.Tasks.GetTasks;

public record ProjectTaskDto(
    Guid Id,
    Guid ProjectId,
    string Title,
    string Description,
    string Status,
    string Priority,
    Guid? AssigneeId,
    DateOnly? DueDate,
    Guid? DependsOnTaskId,
    DateTime CreatedAt);
