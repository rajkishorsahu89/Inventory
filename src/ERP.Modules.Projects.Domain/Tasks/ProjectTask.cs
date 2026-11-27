using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Projects.Domain.Tasks;

public class ProjectTask : Entity
{
    private static readonly ProjectTaskStatus[] StatusOrder =
        [ProjectTaskStatus.ToDo, ProjectTaskStatus.InProgress, ProjectTaskStatus.Review, ProjectTaskStatus.Done];

    public Guid ProjectId { get; private set; }
    public string Title { get; private set; } = null!;
    public string Description { get; private set; } = string.Empty;
    public ProjectTaskStatus Status { get; private set; }
    public TaskPriority Priority { get; private set; }
    public Guid? AssigneeId { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public Guid? DependsOnTaskId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private ProjectTask() { }

    public static ProjectTask Create(
        Guid tenantId, Guid projectId, string title, string description,
        TaskPriority priority, Guid? assigneeId, DateOnly? dueDate,
        ProjectTaskStatus status = ProjectTaskStatus.ToDo)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Task title is required.");

        return new ProjectTask
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProjectId = projectId,
            Title = title,
            Description = description,
            Status = status,
            Priority = priority,
            AssigneeId = assigneeId,
            DueDate = dueDate,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void SetStatus(ProjectTaskStatus status) => Status = status;

    public void Update(string title, string description, TaskPriority priority, Guid? assigneeId, DateOnly? dueDate, Guid? dependsOnTaskId = null)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Task title is required.");

        Title = title;
        Description = description;
        Priority = priority;
        AssigneeId = assigneeId;
        DueDate = dueDate;
        DependsOnTaskId = dependsOnTaskId;
    }
}
