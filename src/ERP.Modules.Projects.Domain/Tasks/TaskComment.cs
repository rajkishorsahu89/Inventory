using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Projects.Domain.Tasks;

public class TaskComment : Entity
{
    public Guid TaskId { get; private set; }
    public string Text { get; private set; } = null!;
    public Guid AuthorId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private TaskComment() { }

    public static TaskComment Create(Guid tenantId, Guid taskId, string text, Guid authorId)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Comment text is required.");

        return new TaskComment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            TaskId = taskId,
            Text = text,
            AuthorId = authorId,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Update(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Comment text is required.");
        Text = text;
    }
}
